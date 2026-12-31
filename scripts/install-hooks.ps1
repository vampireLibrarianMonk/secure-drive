#Requires -Version 5.1
<#
.SYNOPSIS
  Installs the repository's git hooks by pointing core.hooksPath at the
  committed hooks directory (scripts/hooks).

.DESCRIPTION
  Uses git's core.hooksPath so the hooks are version-controlled and shared,
  rather than copying into .git/hooks (which is not tracked). Run once after
  cloning. The pre-commit hook runs a secret scan, a formatting check and a PII scan;
  commit-msg and pre-push run the PII scan on the message and on pushed commits.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\install-hooks.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

git config core.hooksPath 'scripts/hooks'
if ($LASTEXITCODE -ne 0) { throw 'Failed to set core.hooksPath.' }

# Make the hook executable where the filesystem tracks that bit (Linux/macOS).
if ($IsLinux -or $IsMacOS) {
    chmod +x scripts/hooks/pre-commit scripts/hooks/pre-push scripts/hooks/commit-msg
}

Write-Host "Installed git hooks (core.hooksPath = scripts/hooks)." -ForegroundColor Green
Write-Host "pre-commit: secret scan + 'dotnet format --verify-no-changes' + PII scan (tools/pii_scan.py --staged)."
Write-Host "commit-msg: PII scan of the commit message. pre-push: PII scan of every commit being pushed."
Write-Host "The PII scan needs Python 3 (python, py or python3); it is skipped with a warning if absent."
Write-Host "Bypass once with 'git commit --no-verify' / 'git push --no-verify' only for a confirmed false positive."
