#Requires -Version 5.1
<#
.SYNOPSIS
  Loads a manifest of documents into an Emergency Archive vault and verifies
  each one by reading it back and comparing SHA-256. Reusable; contains no
  personal data.
.DESCRIPTION
  SUPPORTED LOAD PATH: tools\VaultCli (the same vault API the app's "Add
  file(s)" flow uses). "VaultCli put" writes the encrypted file AND records it
  in the archive manifest and search index, so the app's VERIFY does not flag
  it. "VaultCli get" reads it back, "VaultCli list" lists the vault, and
  "VaultCli verify" runs the app's archive verification. No headless
  view-model harness is needed for document load or verify.

  Backlog (VaultCli gaps, see the final report): (1) no batch "load" command,
  so every document costs one unlock per call (slow, but correct); (2) no
  "hash-check" command, so read-back writes the decrypted bytes to a temp file
  that is zero-filled and deleted right after the compare; (3) no "search"
  command, so -SearchTerm checks read-back text, not the vault search index.

  The master password is NEVER stored, logged, hardcoded, or passed on a
  command line. The script prompts for it with Read-Host -AsSecureString
  (in memory only) and pipes it to VaultCli on standard input for each call.
  Run this script in an interactive console so the owner can type it.

  For each manifest entry the script: re-checks the source exists, size
  matches, SHA-256 matches, and (for .pdf) starts with %PDF and has no
  /Encrypt marker; stores it at <Category>/<file name> in the vault; reads it
  back; compares SHA-256. Idempotent: an entry already in the vault with the
  same hash is skipped. A different file already at that vault path is a
  failure (never overwritten). Source files are only read, never modified.

  Logs contain paths, SHA-256 and PASS/FAIL only, never document contents.
  The log directory must be git-ignored (default
  <repo>\.agents\tasks\real-load); the script refuses a non-ignored location
  inside a git repository.
.PARAMETER ManifestPath
  JSON array of { path, size, sha256, category }. The survivor explainer is an
  ordinary entry (category Emergency or Other).
.PARAMETER VaultPath
  The vault directory (for example D:\vault). Must already exist and contain a
  vault (scripts\setup-drive.ps1 creates it), unless -CreateVault is given.
.PARAMETER CreateVault
  Create the vault first if none exists (prompts for the password twice).
.PARAMETER VaultCliPath
  VaultCli.exe (or VaultCli.dll, run through dotnet). Default: searched in
  artifacts\publish\windows\VaultCli and tools\VaultCli\bin.
.PARAMETER LogDir
  Where the log is written. Default: <repo>\.agents\tasks\real-load.
.PARAMETER SearchTerm
  Verification option: after loading, read back each text entry (.md, .txt)
  and report PASS/FAIL for whether it contains this term. The term is not
  logged.
.PARAMETER SkipArchiveVerify
  Do not run "VaultCli verify" at the end.
.PARAMETER WhatIf
  Dry run: performs only the read-only source checks, prints the plan, never
  prompts for a password and never touches the vault.
.EXAMPLE
  powershell -File scripts\load-vault.ps1 -ManifestPath .\manifest.json -VaultPath D:\vault -WhatIf
.EXAMPLE
  powershell -File scripts\load-vault.ps1 -ManifestPath .\manifest.json -VaultPath D:\vault -SearchTerm SEEDED-TERM
.NOTES
  Exit code: 0 = no failures, 1 = one or more failed entries or a fatal error.
  Entries whose source file is missing are reported as "not-found gaps" and do
  not by themselves fail the run.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $true)][string]$ManifestPath,
    [Parameter(Mandatory = $true)][string]$VaultPath,
    [switch]$CreateVault,
    [string]$VaultCliPath,
    [string]$LogDir,
    [string]$SearchTerm,
    [switch]$SkipArchiveVerify
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$dryRun = [bool]$WhatIfPreference

# ---------------------------------------------------------------- helpers
function Get-Sha256Hex([byte[]]$Bytes) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($Bytes)) -replace '-', '').ToLowerInvariant() }
    finally { $sha.Dispose() }
}

function Resolve-VaultCli {
    if ($VaultCliPath) {
        if (-not (Test-Path -LiteralPath $VaultCliPath)) { throw "VaultCli not found: $VaultCliPath" }
        $p = (Resolve-Path -LiteralPath $VaultCliPath).Path
    } else {
        $cands = @(Join-Path $repo 'artifacts\publish\windows\VaultCli\VaultCli.exe')
        foreach ($cfg in 'Release', 'Debug') {
            $cands += Get-ChildItem -Path (Join-Path $repo "tools\VaultCli\bin\$cfg") -Filter 'VaultCli.exe' -Recurse -ErrorAction SilentlyContinue | ForEach-Object FullName
            $cands += Get-ChildItem -Path (Join-Path $repo "tools\VaultCli\bin\$cfg") -Filter 'VaultCli.dll' -Recurse -ErrorAction SilentlyContinue | ForEach-Object FullName
        }
        $p = $cands | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
        if (-not $p) { throw 'VaultCli is not built. Build it (dotnet build tools\VaultCli -c Release) or pass -VaultCliPath.' }
    }
    if ($p -like '*.dll') {
        $dn = Get-Command dotnet -ErrorAction SilentlyContinue
        $dotnet = if ($dn) { $dn.Source } else { Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe' }
        if (-not (Test-Path -LiteralPath $dotnet)) { throw 'dotnet not found to run VaultCli.dll.' }
        return @{ File = $dotnet; Prefix = '"' + $p + '"' }
    }
    return @{ File = $p; Prefix = '' }
}

function Quote-Arg([string]$s) { return '"' + ($s -replace '"', '\"') + '"' }

function Read-OwnerPassword([string]$Label) {
    Write-Host ''
    Write-Host '################################################################' -ForegroundColor Yellow
    Write-Host '#  OWNER: TYPE THE VAULT MASTER PASSWORD AT THE PROMPT BELOW.   #' -ForegroundColor Yellow
    Write-Host '#  Nothing is shown as you type. It is kept in memory only and  #' -ForegroundColor Yellow
    Write-Host '#  is never written to disk, a log, or a command line.          #' -ForegroundColor Yellow
    Write-Host '################################################################' -ForegroundColor Yellow
    return (Read-Host -AsSecureString $Label)
}

# Runs VaultCli with the password on stdin. Returns @{ Code; Out; Err }.
# $Passwords: SecureString[] (one line each; create needs two).
function Invoke-VaultCli([string[]]$CliArgs, [System.Security.SecureString[]]$Passwords) {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $script:Cli.File
    $argText = (@($CliArgs | ForEach-Object { Quote-Arg $_ }) + '--password-stdin') -join ' '
    $psi.Arguments = ($script:Cli.Prefix + ' ' + $argText).Trim()
    $psi.UseShellExecute = $false
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true
    $proc = [System.Diagnostics.Process]::Start($psi)
    $errTask = $proc.StandardError.ReadToEndAsync()
    foreach ($sec in $Passwords) {
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
        try {
            $bytes = (New-Object System.Text.UTF8Encoding($false)).GetBytes([Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) + "`n")
            try { $proc.StandardInput.BaseStream.Write($bytes, 0, $bytes.Length) }
            finally { [Array]::Clear($bytes, 0, $bytes.Length) }
        } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
    }
    $proc.StandardInput.Close()
    $out = $proc.StandardOutput.ReadToEnd()
    $proc.WaitForExit()
    return @{ Code = $proc.ExitCode; Out = $out; Err = $errTask.Result }
}

function Write-Log([string]$Status, [string]$Path, [string]$Sha, [string]$Note) {
    $line = "{0}`t{1}`t{2}`t{3}`t{4}" -f (Get-Date -Format 's'), $Status, $Path, $Sha, $Note
    Add-Content -LiteralPath $script:LogFile -Value $line -Encoding UTF8 -WhatIf:$false
}

function Remove-PlainTemp([string]$File) {
    if (Test-Path -LiteralPath $File) {
        $len = (Get-Item -LiteralPath $File).Length
        [IO.File]::WriteAllBytes($File, (New-Object byte[] $len))
        Remove-Item -LiteralPath $File -Force
    }
}

# Reads $RelPath back from the vault into bytes (temp file zeroed and removed).
function Read-Back([string]$RelPath) {
    $tmp = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName())
    try {
        $r = Invoke-VaultCli @('get', $script:Vault, $RelPath, $tmp) @($script:Pw)
        if ($r.Code -ne 0 -or -not (Test-Path -LiteralPath $tmp)) { return $null }
        return , [IO.File]::ReadAllBytes($tmp)
    } finally { Remove-PlainTemp $tmp }
}

# ---------------------------------------------------------------- setup
if (-not (Test-Path -LiteralPath $ManifestPath)) { throw "Manifest not found: $ManifestPath" }
$entries = @(Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json | ForEach-Object { $_ })
foreach ($e in $entries) {
    foreach ($k in 'path', 'size', 'sha256', 'category') {
        if ($null -eq $e.$k -or "$($e.$k)" -eq '') { throw "Manifest entry is missing '$k'." }
    }
    if ($e.category -match '[\\/:*?"<>|]') { throw "Invalid category name in manifest: $($e.category)" }
}

if (-not $LogDir) { $LogDir = Join-Path $repo '.agents\tasks\real-load' }
New-Item -ItemType Directory -Force -Path $LogDir -WhatIf:$false | Out-Null
$gitOk = Get-Command git -ErrorAction SilentlyContinue
if ($gitOk) {
    $ErrorActionPreference = 'Continue'
    $inRepo = (& git -C $LogDir rev-parse --is-inside-work-tree 2>$null) -eq 'true'
    if ($inRepo) {
        & git -C $LogDir check-ignore -q (Join-Path $LogDir 'load.log') 2>$null
        if ($LASTEXITCODE -ne 0) { throw "Log directory is inside a git repository but is not git-ignored: $LogDir" }
    }
    $ErrorActionPreference = 'Stop'
}
$script:LogFile = Join-Path $LogDir ("load-{0}{1}.log" -f (Get-Date -Format 'yyyyMMdd-HHmmss'), $(if ($dryRun) { '-whatif' } else { '' }))
Set-Content -LiteralPath $script:LogFile -Value "# load-vault log (paths + SHA-256 + status only). dryRun=$dryRun" -Encoding UTF8 -WhatIf:$false

$script:Vault = $VaultPath.TrimEnd('\', '/')
$counts = @{ Loaded = 0; Skipped = 0; Failed = 0; NotFound = 0; SearchPass = 0; SearchFail = 0 }

# ---------------------------------------------------------------- phase 1: source checks (read-only)
$plan = @()
$usedNames = @{}
foreach ($e in $entries) {
    $src = [string]$e.path
    $sha = ([string]$e.sha256).ToLowerInvariant()
    if (-not (Test-Path -LiteralPath $src -PathType Leaf)) {
        $counts.NotFound++; Write-Log 'NOT-FOUND' $src $sha 'source missing'; Write-Host "NOT-FOUND  $src"; continue
    }
    $bytes = [IO.File]::ReadAllBytes($src)
    $fail = $null
    if ($bytes.Length -ne [int64]$e.size) { $fail = 'size mismatch' }
    elseif ((Get-Sha256Hex $bytes) -ne $sha) { $fail = 'sha256 mismatch vs manifest' }
    elseif ($src -like '*.pdf') {
        $head = [Text.Encoding]::ASCII.GetString($bytes, 0, [Math]::Min(5, $bytes.Length))
        if ($head -ne '%PDF-') { $fail = 'not a PDF (missing %PDF- header)' }
        elseif ([Text.Encoding]::ASCII.GetString($bytes).Contains('/Encrypt')) { $fail = 'PDF is encrypted (/Encrypt present)' }
    }
    [Array]::Clear($bytes, 0, $bytes.Length)
    if ($fail) { $counts.Failed++; Write-Log 'FAIL' $src $sha $fail; Write-Host "FAIL       $src ($fail)"; continue }

    $name = [IO.Path]::GetFileName($src) -replace '[\\/:*?"<>|]', '_'
    $rel = "$($e.category)/$name"
    if ($usedNames.ContainsKey($rel.ToLowerInvariant())) {
        $rel = "$($e.category)/$($sha.Substring(0, 8))-$name"
    }
    $usedNames[$rel.ToLowerInvariant()] = $true
    $plan += [pscustomobject]@{ Src = $src; Sha = $sha; Rel = $rel }
}

if ($dryRun) {
    foreach ($p in $plan) {
        Write-Host "WHATIF     would load -> $($p.Rel)  [$($p.Sha.Substring(0, 12))...]"
        Write-Log 'WHATIF' $p.Src $p.Sha "would load as $($p.Rel)"
    }
    $counts.Skipped = $plan.Count
}
else {
    # ------------------------------------------------------------ phase 2: load + read back
    $script:Cli = Resolve-VaultCli
    $vaultExists = (Test-Path -LiteralPath $script:Vault) -and (Get-ChildItem -LiteralPath $script:Vault -Force -ErrorAction SilentlyContinue | Select-Object -First 1)
    if (-not $vaultExists -and -not $CreateVault) { throw "No vault found at $($script:Vault). Create it first (scripts\setup-drive.ps1) or pass -CreateVault." }

    if (-not $vaultExists) {
        $p1 = Read-OwnerPassword 'NEW master password'
        $p2 = Read-OwnerPassword 'Repeat master password'
        $r = Invoke-VaultCli @('create', $script:Vault) @($p1, $p2)
        if ($r.Code -ne 0) { throw "Vault create failed (exit $($r.Code))." }
        $script:Pw = $p1
    } else {
        $script:Pw = Read-OwnerPassword 'Vault master password'
    }

    $list = Invoke-VaultCli @('list', $script:Vault) @($script:Pw)
    if ($list.Code -ne 0) { throw "Could not unlock or list the vault (exit $($list.Code)). Wrong password?" }
    $existing = @{}
    foreach ($l in ($list.Out -split "`r?`n")) { if ($l -and $l -notmatch ': listed\.$') { $existing[$l.Trim().Replace('\', '/').ToLowerInvariant()] = $true } }

    foreach ($p in $plan) {
        try {
            if ($existing.ContainsKey($p.Rel.ToLowerInvariant())) {
                $back = Read-Back $p.Rel
                if ($null -ne $back -and (Get-Sha256Hex $back) -eq $p.Sha) {
                    $counts.Skipped++; Write-Log 'SKIP' $p.Src $p.Sha "already in vault as $($p.Rel)"; Write-Host "SKIP       $($p.Rel) (already present, hash matches)"
                } else {
                    $counts.Failed++; Write-Log 'FAIL' $p.Src $p.Sha "different content already at $($p.Rel); not overwritten"; Write-Host "FAIL       $($p.Rel) (different content already in vault)"
                }
                continue
            }
            $put = Invoke-VaultCli @('put', $script:Vault, $p.Rel, $p.Src) @($script:Pw)
            if ($put.Code -ne 0) { throw "put failed (exit $($put.Code))" }
            $back = Read-Back $p.Rel
            if ($null -eq $back) { throw 'read-back failed' }
            $backSha = Get-Sha256Hex $back
            if ($backSha -ne $p.Sha) { throw 'read-back SHA-256 mismatch' }
            $counts.Loaded++; Write-Log 'PASS' $p.Src $p.Sha "loaded as $($p.Rel), read-back hash matches"; Write-Host "PASS       $($p.Rel)"
        } catch {
            $counts.Failed++; Write-Log 'FAIL' $p.Src $p.Sha $_.Exception.Message; Write-Host "FAIL       $($p.Rel) ($($_.Exception.Message))"
        }
    }

    # ------------------------------------------------------------ phase 3: optional verification
    if ($SearchTerm) {
        foreach ($p in $plan) {
            if ($p.Src -notmatch '\.(md|txt)$') { continue }
            $back = Read-Back $p.Rel
            $hit = $false
            if ($null -ne $back) { $hit = [Text.Encoding]::UTF8.GetString($back).IndexOf($SearchTerm, [StringComparison]::OrdinalIgnoreCase) -ge 0 }
            if ($hit) { $counts.SearchPass++; Write-Log 'SEARCH-PASS' $p.Src $p.Sha 'term found in read-back text'; Write-Host "SEARCH-PASS $($p.Rel)" }
            else { $counts.SearchFail++; Write-Log 'SEARCH-FAIL' $p.Src $p.Sha 'term not found'; Write-Host "SEARCH-FAIL $($p.Rel)" }
        }
    }
    if (-not $SkipArchiveVerify) {
        $v = Invoke-VaultCli @('verify', $script:Vault) @($script:Pw)
        $overall = ($v.Out -split "`r?`n" | Where-Object { $_ -match '^OVERALL' } | Select-Object -First 1)
        Write-Log $(if ($v.Code -eq 0) { 'ARCHIVE-VERIFY-PASS' } else { 'ARCHIVE-VERIFY-FAIL' }) $script:Vault '' "exit $($v.Code)"
        Write-Host "ARCHIVE VERIFY: $overall"
        if ($v.Code -ne 0) { $counts.Failed++ }
    }
    $script:Pw.Dispose()
}

# ---------------------------------------------------------------- summary
Write-Host ''
Write-Host '==== SUMMARY ===='
Write-Host ("  Loaded:          {0}" -f $counts.Loaded)
Write-Host ("  Skipped:         {0}{1}" -f $counts.Skipped, $(if ($dryRun) { '  (dry run: nothing written)' } else { '' }))
Write-Host ("  Failed:          {0}" -f $counts.Failed)
Write-Host ("  Not-found gaps:  {0}" -f $counts.NotFound)
if ($SearchTerm -and -not $dryRun) { Write-Host ("  Search term:     {0} pass, {1} fail" -f $counts.SearchPass, $counts.SearchFail) }
Write-Host "  Log:             $script:LogFile"
Write-Log 'SUMMARY' '' '' ("loaded=$($counts.Loaded) skipped=$($counts.Skipped) failed=$($counts.Failed) notFound=$($counts.NotFound)")
if ($counts.Failed -gt 0 -or $counts.SearchFail -gt 0) { exit 1 }
exit 0
