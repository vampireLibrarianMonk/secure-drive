# Security Audit Log

A dated record of every security-verification run (dependency audit, secret
scan, test suite, SBOM) plus the release-record template. Re-run the commands
below before tagging any release and append a new entry — this file is the
paper trail that backs the claims in
[HARDENING.md](HARDENING.md) and [SECURITY-REVIEW.md](SECURITY-REVIEW.md).

## Repeatable commands

```powershell
# Dependency vulnerability audit (incl. transitive):
dotnet list EmergencyArchive.slnx package --vulnerable --include-transitive

# Secret scan:
powershell -ExecutionPolicy Bypass -File scripts/scan-secrets.ps1

# Full test suite (no host SDK needed — pinned container):
powershell -ExecutionPolicy Bypass -File scripts/build-in-docker.ps1 -Action test

# SBOM (CycloneDX 1.7):
powershell -ExecutionPolicy Bypass -File scripts/generate-sbom.ps1
```

## 2026-11-14 — post red/blue round 6 verification

| Check | Tool / command | Result |
|---|---|---|
| Dependency audit | `dotnet list package --vulnerable --include-transitive` (nuget.org advisory DB) | **Zero vulnerable packages** across all 14 projects, incl. transitive |
| Secret scan | `scripts/scan-secrets.ps1` | **Clean** — no candidates found |
| Test suite | `scripts/build-in-docker.ps1 -Action test` (pinned `mcr.microsoft.com/dotnet/sdk:10.0`) | **316 tests, 0 failures** (Integrity 10, Core 43, Search 46, Crypto 113, Sync 43, UI 60) |
| SBOM | `scripts/generate-sbom.ps1` | Regenerated — CycloneDX 1.7, **50 components** (`sbom/bom.json`, git-ignored; ship with the release) |
| Notes | — | Round 6 fixes live (KDBX hardening, scanner hardening, single-instance guard, password posture); Cryptomator interop drill and power-loss drill remain manual items |

## 2026-11-16 - post-0.5.0 audit (round 7) verification

| Check | Tool / command | Result |
|---|---|---|
| Dependency audit | `dotnet list package --vulnerable --include-transitive` (nuget.org advisory DB) | **Zero vulnerable packages** across all 15 projects, incl. transitive |
| Secret scan | `scripts/scan-secrets.ps1` | **Clean** |
| Format | `dotnet format EmergencyArchive.slnx --verify-no-changes` | **Clean** |
| Test suite | `dotnet test EmergencyArchive.slnx -c Release` (local SDK 10.0.400; Docker engine not running) | **323 tests, 0 failures** (Integrity 10, Core 43, Search 48, Crypto 119, Sync 43, UI 60) |
| SBOM | not regenerated (no package changes this round) | `sbom/bom.json` figures above still apply |
| Notes | - | Round 7 fixes live (KDBX exception mapping, reader overflow, export sanitising, export truncation, HTML extraction regex timeout); manual drills unchanged |
## 2026-12-30 - HTML credential page removed (commit 01ee448)

| Check | Result |
|---|---|
| Attack surface removed | The dormant HTML credential-export page (`CredentialPageBuilder`, `tools/ExportCredentialPage/`, its Playwright tests and `docs/design/CREDENTIAL-PAGE.md`) was deleted. The page was never wired into the app; it would have written an on-disk HTML file. The native password manager and KDBX export are the only credential paths. |
| Doc review | The security docs held no threat-model entry for the page. Corrections from the review are listed in `.agents/tasks/security-doc-review/report.md`. |
| Test suite | **321 tests, 0 failures** (Integrity 10, Core 43, Search 48, Crypto 119, Sync 37, UI 61, VaultCli 3), Docker `sdk:10.0`, measured in 01ee448. Not re-run for the doc-only review commit. |
| Format / secret scan | `dotnet format --verify-no-changes` and `scripts/scan-secrets.ps1` clean in 01ee448 |
## Release record template (copy per release)

```markdown
## Release vX.Y.Z — security record (YYYY-MM-DD)

| Check | Result |
|---|---|
| Dependency audit | <zero vulnerable / list> |
| Secret scan | <clean / findings> |
| Test suite | <N tests, 0 failures> |
| SBOM | CycloneDX 1.7, <N> components — attached to the release |
| Cryptomator interop drill | <passed — Cryptomator version X.Y.Z / pending> |
| Checksums + provenance | SHA256SUMS.txt + build-provenance attestation attached |
| Known limitations | See SECURITY-REVIEW.md residual-risk section (unchanged / updated) |
```
