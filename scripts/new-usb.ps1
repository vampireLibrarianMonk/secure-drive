#Requires -Version 5.1
<#
.SYNOPSIS
  Prepares a USB drive with the Emergency Archive layout (spec section 4).

.DESCRIPTION
  Creates the standard on-drive layout:

      START-WINDOWS.exe   (copied by setup-drive.ps1 from the published build; not created here)
      START-LINUX         (written by setup-drive.ps1; not created here)
      README.txt          (created)
      app\windows\        (created)
      app\linux-x64\      (created)
      app\resources\      (created; USER-GUIDE.md copied here if present)
      vault\              (created; encrypted archive lives here - NEVER put plaintext here)
      public\             (created)
      public\RECOVERY-INSTRUCTIONS.txt  (created)

  The script only ADDS files; it never deletes existing content. It refuses to
  touch a non-empty drive without -Force, and never touches the system drive.

.PARAMETER DriveLetter
  Drive letter of the target USB drive, e.g. D.

.PARAMETER Force
  Allow running against a drive that already contains files (nothing is deleted).
.PARAMETER SkipVault
  Do not create the empty vault\ folder (the vault is created later, by the app or VaultCli).

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\new-usb.ps1 -DriveLetter D
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[A-Za-z]$')]
    [string]$DriveLetter,

    [switch]$Force,
    [switch]$SkipVault
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$root = '{0}:\' -f $DriveLetter.ToUpperInvariant()

# --- Safety checks ---------------------------------------------------------
if (-not (Test-Path $root)) { throw "Drive $root was not found." }

$systemDrive = $env:SystemDrive.TrimEnd(':')
if ($DriveLetter.ToUpperInvariant() -eq $systemDrive) {
    throw "Refusing to operate on the system drive $root."
}

$markerPath = Join-Path $root '.emergency-archive-drive.json'
# OS-created folders that exist on any freshly formatted drive are not user data.
$osSystemEntries = @('System Volume Information', '$RECYCLE.BIN', 'RECYCLER', 'RECYCLED')
$existingItems = @(
    Get-ChildItem -Force -LiteralPath $root -ErrorAction SilentlyContinue |
        Where-Object { $osSystemEntries -notcontains $_.Name }
)
if ($existingItems.Count -gt 0 -and -not $Force -and -not (Test-Path $markerPath)) {
    throw (@"
Drive $root already contains $($existingItems.Count) item(s).
If you are certain it is safe to add files to it, re-run with -Force.
This script never deletes existing content.
"@)
}

$volume = Get-Volume -DriveLetter $DriveLetter.ToUpperInvariant() -ErrorAction SilentlyContinue
if ($volume) {
    Write-Host ("Target: {0} ({1:N1} GB free of {2:N1} GB, {3})" -f `
        $root, ($volume.SizeRemaining / 1GB), ($volume.Size / 1GB), $volume.FileSystemType)
}

# --- Folder layout (spec section 4) ----------------------------------------
Write-Host 'Creating folder layout...'
$folders = @(
    (Join-Path $root 'app\windows'),
    (Join-Path $root 'app\linux-x64'),
    (Join-Path $root 'app\resources'),
    (Join-Path $root 'vault'),
    (Join-Path $root 'public')
)
if ($SkipVault) { $folders = @($folders | Where-Object { $_ -ne (Join-Path $root 'vault') }) }
foreach ($folder in $folders) {
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Write-Host "  + $folder"
}

# --- README.txt -------------------------------------------------------------
$readmePath = Join-Path $root 'README.txt'
$readme = @"
EMERGENCY ARCHIVE
=================

This USB drive contains an encrypted emergency document archive.

WHAT IS ON THIS DRIVE
  app\        the Emergency Archive application
  vault\      the encrypted archive (many encrypted files; do not modify or move them)
  public\     recovery instructions readable without any password

HOW TO USE IT
  1. Plug this drive into a Windows or Linux computer.
  2. Windows: run START-WINDOWS.exe. Linux: open a terminal here and run
     ./START-LINUX (run "chmod +x START-LINUX" first if needed).
  3. Enter the archive password.
  4. Search for the document you need, open or export it.
  5. Click LOCK (or close the application) when finished.

BACKUP
  Keep more than one copy of this drive, in different places (for example
  one at home and one with a trusted relative). Every copy opens with the
  same single password. Store the password separately from the drives, and
  make sure a trusted person can find it. There is no password reset.
WHAT TO PUT IN IT
  Do this while you are well, not later. Start with the Emergency folder:
  names and numbers to call, and where originals and keys are kept. Then add
  your will, health care directive, insurance, accounts and ID details.
  A partial archive is far better than none.
IMPORTANT RULES
  - Do not save, move, rename, or delete any file inside 'vault\'.
  - If the application reports an integrity problem, do not modify
    anything on this drive; see 'public\RECOVERY-INSTRUCTIONS.txt'.
  - Opening a document may leave temporary traces on the host computer.
    Prefer a computer you trust.
  - If you are not the archive owner, contact the person who gave you
    this drive for the password.

"@
Set-Content -Path $readmePath -Value $readme -Encoding ASCII
Write-Host "  + $readmePath"

# --- public\RECOVERY-INSTRUCTIONS.txt ---------------------------------------
$recoveryPath = Join-Path $root 'public\RECOVERY-INSTRUCTIONS.txt'
$recovery = @"
EMERGENCY ARCHIVE - RECOVERY INSTRUCTIONS
=========================================

PURPOSE
  This file explains how to recover the encrypted documents on this USB
  drive WITHOUT the Emergency Archive application, using only the archive
  password and maintained open-source software. It contains no secrets:
  never write the password or any key material into this file.

ENCRYPTION FORMAT
  The documents are stored in a Cryptomator vault (format 8, cipher
  combination SIV_GCM). This is a publicly documented, open-source
  encryption format:

    - Format documentation: https://docs.cryptomator.org (Security section)
    - Format source: https://github.com/cryptomator/cryptolib
    - KDF: scrypt (parameters are stored in vault\masterkey.cryptomator)

  Unlocking requires exactly one secret: the archive password given to you
  by the archive owner. There is no other key on this drive.

WHERE THE ENCRYPTED DATA LIVES
  vault\                        the complete encrypted vault
  vault\masterkey.cryptomator   password-based key material (do not delete)
  vault\vault.cryptomator       signed vault configuration (do not delete)
  vault\d\                      the encrypted documents and folder structure

RECOVERY PROCEDURE (RECOMMENDED)
  1. On any Windows, macOS, or Linux computer, install the free, open
     source Cryptomator application: https://cryptomator.org
  2. Plug in this USB drive.
  3. In Cryptomator choose "Add Vault" -> "Open existing vault" (or
     "Use masterkey file") and select vault\masterkey.cryptomator on this
     drive.
  4. Enter the archive password. The vault opens as a virtual drive.
  5. Copy the documents you need to the computer.
  6. Lock the vault in Cryptomator before unplugging the drive.

RECOVERY PROCEDURE (WITHOUT INSTALLING SOFTWARE)
  The format is fully documented (links above). A technically competent
  person can decrypt it with any standard crypto library: the KEK is
  scrypt(password, salt, N, r, p=1, 32 bytes); the two AES-256 masterkeys
  are AES-KW wrapped; file names and contents are protected with AES-SIV
  and AES-GCM as specified in the Cryptomator format 8 documentation.

IMPORTANT RULES
  - Do not save, move, rename, or delete any file inside 'vault\'.
  - If the application reports an integrity problem, stop writing to this
    drive, keep it safe, and check whether another replica exists.
  - This file is missing: contact the archive owner; a fresh copy can be
    exported from Setup Mode.

VERSION NOTE
  Format identification: Cryptomator vault format 8, masterkey file
  version 999, KDF parameters as recorded in masterkey.cryptomator.
"@
Set-Content -Path $recoveryPath -Value $recovery -Encoding ASCII
Write-Host "  + $recoveryPath"

# --- app\resources\USER-GUIDE.md --------------------------------------------
$userGuideSource = Join-Path $repoRoot 'docs\USER-GUIDE.md'
if (Test-Path $userGuideSource) {
    Copy-Item $userGuideSource (Join-Path $root 'app\resources\USER-GUIDE.md') -Force
    Write-Host "  + $(Join-Path $root 'app\resources\USER-GUIDE.md')"
}

# --- Drive marker (used for replica identification and safe re-runs) --------
$marker = [ordered]@{
    schema     = 'emergency-archive-usb'
    layoutVer  = 1
    createdUtc = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    archiveId  = $null
    archiveVer = $null
    status     = 'layout-scaffolded'
}
$marker | ConvertTo-Json | Set-Content -Path $markerPath -Encoding ASCII
Write-Host "  + $markerPath"

Write-Host ''
Write-Host "Drive $root prepared." -ForegroundColor Green
Write-Host 'Note: this script creates the layout only. Run scripts\setup-drive.ps1 (or see docs\FIRST-USE.md) to add START-WINDOWS.exe / START-LINUX.'
