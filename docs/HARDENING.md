# Hardening status (spec section 28, Phase 7)

Working checklist for the hardening pass. Anything not checked is either
scheduled or documented as a manual step for the archive owner.

| Item | Status | Where |
|---|---|---|
| SBOM generation | ✅ Done — `scripts/generate-sbom.ps1` → `sbom/bom.json` (CycloneDX 1.7, 50 components; committed in-repo; [plain-language summary](../sbom/SBOM.md)), regenerated per release | sbom/ |
| Cryptographic architecture review | ✅ Done — format decision + rationale + verified format summary | docs/CRYPTOGRAPHY.md |
| Static analysis | ✅ On by default — .NET analyzers, nullable reference types, `TreatWarningsAsErrors` across all projects; `dotnet format --verify-no-changes` runs in CI on every push and PR (job `quality-gate`) | Directory.Build.props |
| Secret scanning | ✅ Automated in CI on every push and PR (job `quality-gate`) — `scripts/scan-secrets.ps1` (private keys, hardcoded credentials, cloud tokens, hex blobs); allowlist documented in the script | scripts/scan-secrets.ps1 |
| PII scanning | ✅ Local git hooks (pre-commit, commit-msg, pre-push) run `tools/pii_scan.py` — SSN, card numbers, personal email, phone, VIN, plus the owner's own names and addresses as salted hashes in a git-ignored folder; masked output; see [PII-SCANNING.md](PII-SCANNING.md) | tools/pii_scan.py, scripts/hooks/ |
| Dependency audit | ✅ Automated in CI on every push and PR (job `quality-gate`, fails on any vulnerable or unauditable package) — `dotnet list EmergencyArchive.slnx package --vulnerable --include-transitive` reports **zero vulnerable packages** (re-verified 2026-11-14 incl. transitive; secret scan clean) ; central package pinning keeps the graph reviewable | Directory.Packages.props |
| Security audit log | ✅ Dated record of every verification run (dependency audit, secret scan, suite, SBOM) plus a per-release template | docs/SECURITY-AUDIT-LOG.md |
| Corruption testing | ✅ Automated — tampered headers/masterkey/config, truncated files, flipped bits in chunks, corrupted vault files detected and reported (Crypto + Search test suites) | tests/ |
| Power-loss / interruption testing | ✅ Automated — staged per-file writes (temp + atomic move), manifest written last as commit marker, interrupted-update idempotency test | tests/EmergencyArchive.Sync.Tests |
| KDBX import bounds | ✅ Automated — attacker-chosen KDF parameters (memory/passes/rounds/parallelism) capped before execution; header, VariantDictionary, block-stream, decompression, and entry-count bounds; hostile files fail fast (red/blue round 6) | tests/EmergencyArchive.Crypto.Tests/KdbxHardeningTests |
| KDBX audit hardening | ✅ Automated for the cases tested, mapped but untested for the rest - `KdbxCodec.Read` maps framework, BouncyCastle `CryptoException` and out-of-memory failures to `KdbxFormatException`. Tests cover overflowing lengths, bad base64, wrong IV length, DOCTYPE / external-entity / entity-expansion payloads and export of XML-forbidden characters. Corrupt gzip, BouncyCastle errors, wrong seed/key lengths and the OOM mapping are not exercised by a test (audit round 7) | tests/EmergencyArchive.Crypto.Tests/KdbxAuditHardeningTests |
| HTML text-extraction time bound | ✅ Automated - tag-stripping regexes carry a 2 s timeout; 8 MiB of unterminated tags took ~24 s before and now falls back to name-only indexing (audit round 7) | tests/EmergencyArchive.Search.Tests/DocumentTextExtractorTests |
| Source-scan hardening | ✅ Automated — symlinks/junctions planted in source folders are never followed; per-document size cap (2 GiB) | tests/EmergencyArchive.Sync.Tests/SourceScannerHardeningTests |
| Vault path traversal | ✅ Automated — `..`, empty, and absolute-ish paths rejected; plaintext names/contents never reach the disk | tests/EmergencyArchive.Crypto.Tests/VaultPathHardeningTests |
| Single-instance guard | ✅ Automated — a second application instance opening the same archive is refused (`VaultInUseException`); concurrent cross-instance writes can no longer interleave | tests/EmergencyArchive.Crypto.Tests/VaultInstanceGuardTests |
| Release supply chain | ✅ Automated — every release publishes SHA256 checksums and a build-provenance attestation (verifiable with `gh attestation verify <file> -R <owner>/<repo>`) | .github/workflows/release.yml |
| Recovery testing | ✅ Automated + procedure — full vault round-trips, index rebuild after corruption (spec §24), recovery instructions deployed to `public\`; manual Cryptomator-app round-trip is a pre-release checklist item | docs/RECOVERY.md |

## Test counts

Measured in the pinned Docker SDK image at commit 01ee448: **321 tests, 0 failures (Integrity 10, Core 43, Search 48, Crypto 119, Sync 37, UI 61, VaultCli 3)**. Audit round 7 had measured 323 (Sync 43, UI 60, VaultCli not listed); Sync is lower because 01ee448 deleted its page-builder tests. The SBOM figure above (50 components) was regenerated and re-confirmed against the current pins when `sbom/SBOM.md` was added.

## Manual pre-release checklist

- [ ] Cryptomator interop drill (both directions — exact procedure below).
- [ ] Power-loss drill on real hardware: pull the drive during UPDATE ARCHIVE
      on the actual USB stick, confirm the previous version survives and the
      next update re-commits cleanly.
- [ ] Linux desktop smoke: run the published linux-x64 UI on a real Linux
      desktop (Docker validates the binaries; rendering needs a display).
- [ ] Confirm the latest `quality-gate` CI run on the release commit is green
      (format, secret scan and vulnerable-package audit now run automatically
      on every push and PR); regenerate and commit `sbom/bom.json` (it can also be attached to the release artifacts).
      Branch protection must mark the `Quality gate` job as a required check
      (a GitHub repository setting the owner configures); until then the gate
      reports but does not block merges.

### Cryptomator interop drill (run before every release)

Prerequisites: the official Cryptomator application installed, the current
build (`scripts/publish.ps1` or the release ZIP), and the archive password.

**Direction 1 — our vault opens in Cryptomator:**

1. Create a scratch vault with our tooling:
   `dotnet run --project tools/VaultCli -- create <scratch-dir>`
   (or a temporary drive via `scripts/setup-drive.ps1 -DriveLetter E -SkipVault`,
   then the app's CREATE YOUR ARCHIVE screen).
2. Add one known document through `VaultCli put <scratch-dir> test.txt <file>`.
3. Open Cryptomator → *Add Vault* → *Open existing vault* → select
   `<scratch-dir>/masterkey.cryptomator` → enter the password → unlock.
4. Verify the document `test.txt` appears with its cleartext name and content.

**Direction 2 — a Cryptomator vault opens in our app:**

1. In Cryptomator, create a new vault (default settings) at `<dir2>` and copy
   a known file into the unlocked virtual drive.
2. Lock it in Cryptomator, then:
   `VaultCli list <dir2>` and enter that vault's password — the copied
   document must be listed.
3. Optionally point the UI at it (`EMERGENCY_ARCHIVE_VAULT_PATH=<dir2>`) and
   confirm browse/search/find.

**Pass criteria:** both directions list the expected documents with correct
names and readable contents; no errors in either application. Record the
Cryptomator version used in the release notes.

## Known limits (documented, not defects)

- UI-side 5-second password delay is anti-hammering only — offline attacks
  are stopped by scrypt cost + password strength (docs/THREAT-MODEL.md).
- Deterministic AES-SIV name encryption leaks name equality within a
  directory (inherent to the Cryptomator format).
- File sizes and directory fan-out are visible in ciphertext (inherent).
- Secrets in managed memory: typed passwords, the KeePass file password and
  decrypted KDBX XML are .NET strings and cannot be zeroized. The inner stream
  key and decrypted payload buffers in the KDBX readers are not zeroed either.
- Exports (`.kdbx` and plaintext documents) leave the encrypted vault by
  design; nothing prevents saving them inside the archive folder or a synced
  directory. The export KDF (Argon2id, 1 GiB, 4 passes) protects the `.kdbx`
  only as well as its password.
- The clipboard is cleared unconditionally 30 s after a copy (it can wipe
  something the user copied later), and Windows clipboard history (Win+V) can
  retain the secret.
- KDBX import accepts Argon2 memory up to 2 GiB before authentication; a
  low-RAM machine gets an out-of-memory error. Import is password-only (no key
  files). Duplicate imports are not de-duplicated.
- Export silently drops characters XML 1.0 cannot carry (a judgment call; the
  alternative is to refuse the export).
- PDF extraction relies on PdfPig (page cap 5,000, character cap) and is
  guarded only by the catch-all in `DocumentTextExtractor`; a hostile PDF could
  still consume CPU or memory within that cap.
- CJK matching works per character after segmentation; trigram tokenizer is a
  possible future upgrade for longer substring semantics.
