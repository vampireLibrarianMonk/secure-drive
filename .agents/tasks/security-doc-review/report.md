# Security documentation accuracy review

Scope: docs/SECURITY-OVERVIEW.md, SECURITY-REVIEW.md, THREAT-MODEL.md, HARDENING.md, CRYPTOGRAPHY.md, SECURITY-AUDIT-LOG.md. No root SECURITY.md or SECURITY.markdown exists. Tree at HEAD e6ecf6c. No application code changed.

## Deleted credential page (commit 01ee448)

`git grep` over the six docs for `CredentialPageBuilder`, `ExportCredentialPage`, `CREDENTIAL-PAGE`, `credential page`, `credential-page` found no live reference before this review. None of the docs had a threat-model or attack-surface entry for the page, and none linked to `docs/design/CREDENTIAL-PAGE.md`. Matches for "HTML" are the HTML text extractor (round 7, finding 7.5), which still exists. Change: SECURITY-AUDIT-LOG.md gets a dated entry (2026-12-30, 01ee448) recording the removed surface. The remaining mentions are in that entry and in test-count notes that name the commit.

## Per document

| Doc | Checked | Result | Change |
|---|---|---|---|
| CRYPTOGRAPHY.md | scrypt N=2^20, r=8, p=1 (`VaultMasterkeyFile.DefaultScryptCostParam`, `DefaultScryptBlockSize`, `DeriveKek`); masterkey version 999 (`LegacyVersion`), 8-byte salt (`SaltLength`); chunk 32 KiB (`VaultContent.ChunkPayloadSize`), 68-byte header (`HeaderSize`); shorteningThreshold 220 (`VaultConfigFile.DefaultShorteningThreshold`); pepper accepted but not passed (`VaultStore.Create`, `Persist`); KDBX read 3.1/4.x (`KdbxCodec`), write KDBX 4 Argon2id + AES-256-CBC + ChaCha20 inner stream (`Kdbx4Writer`); `credentials/credentials.json` (`VaultPaths.CredentialsPath`); RFC 5297 A.1 test (`Rfc5297SivTests`) | Mostly accurate. **Wrong:** "Setup Mode can lower this [scrypt cost]". `VaultStore.Create` is called with defaults in `MainWindowViewModel.Create.cs:88` and `tools/VaultCli/Program.cs:111`; nothing in the UI or CLI exposes the cost (only `tools/CaptureScreens` lowers it for screenshots). **Stale:** interop round-trip "before the first release"; v0.2.0 to v0.5.0 are tagged and the audit log records no completed run. | Both sentences corrected. |
| SECURITY-OVERVIEW.md | same crypto claims; "Setup Mode lets you lower" cost; test count; unsigned downloads | **Wrong:** Setup Mode claim (same evidence). **Stale:** 323 tests. | Setup Mode sentence corrected; count set to 321; SmartScreen bullet points to the user guide (`docs/USER-GUIDE.md` Part 4 shows `reference_images/windows-smartscreen-run-anyway.png`). Links resolve. |
| SECURITY-REVIEW.md | crypto summary (matches code, see above); 2 GiB cap (`SourceScanner.MaxScanFileBytes`); KDBX caps (`KdbxKeyDerivation.MaxArgon2MemoryKib` 2 GiB, `MaxArgon2Iterations` 64, `MaxArgon2Parallelism` 64); clipboard 30 s (`MainWindow.axaml.cs:86`); SHA256SUMS.txt and `attest-build-provenance` over `dist/*.zip` (`release.yml`); signing step stubbed and commented out (`release.yml`) | Accurate except the suite size. **Stale:** "323 tests" as the current figure. | Header notes 323 at round 7 and 321 now; unsigned-binary bullet cites the screenshot. Round tables are history and were left alone. |
| THREAT-MODEL.md | 5 s interval (`AttemptRateLimiter.MinimumInterval`); 30 s clipboard; export KDF 1 GiB Argon2id, 4 passes (`KdbxCredentialMapper`: 1024 MiB, Iterations 4); 2 GiB per-file cap; symlink skipping; KDBX bounds | Accurate. The password-manager credential path was missing from Assets. | One Assets line added (stored credentials and exported `.kdbx`). |
| HARDENING.md | release supply chain row (SHA256 checksums, attestation) matches `release.yml`; SBOM count; test counts; known limits (export KDF, 30 s clipboard, 2 GiB import) | **Stale:** SBOM "48 components"; local `sbom/bom.json` has 50 and the 2026-11-14 audit-log entry says 50. **Stale:** 323 tests. | Count 50; test line reworked to 321. |
| SECURITY-AUDIT-LOG.md | commands exist (`scripts/scan-secrets.ps1`, `build-in-docker.ps1`, `generate-sbom.ps1`); history entries | History accurate as of its dates. | Added the 2026-12-30 entry. Earlier entries untouched. |

## Test counts

321 tests, 0 failures (Integrity 10, Core 43, Search 48, Crypto 119, Sync 37, UI 61, VaultCli 3) comes from the Docker run recorded in the message of 01ee448. `git diff 01ee448 HEAD -- src tests tools` shows no code or test change since (only `scripts/new-usb.ps1`). I did not re-run the suite for this docs-only commit.

## Not changed / notes

- Historical statements in round 6 and round 7 (316 and 323 tests, "15 projects") describe those dates and stay.
- `Kdbx4Writer.cs` line 6 comment says the Argon2 cost record is "public: the credential exporter". The exporter tool is gone; the record is still used by `KdbxCredentialMapper`. Code comment only; not edited in this docs task.
- No security gap in code was found, so no BACKLOG.md item was added.
- Unsigned Windows binaries: docs already say so correctly; no signing step runs (`release.yml`).