# Security Review — Emergency Archive

This records an internal adversarial review pass (five focused rounds plus a
due-diligence sweep), a **red/blue cycle over the post-0.4.0 surfaces**
(round 6), a **post-0.5.0 audit of the password manager, KDBX import/export
and UI** (round 7), and, importantly, an **honest statement of residual risk**.
It is not a substitute for an independent third-party audit.

Scope reviewed at commit-level with tests added for each fix. As of round 6
the full suite was 316 tests; as of round 7 it was 323 tests, 0 failures (Integrity 10, Core 43, Search 48, Crypto 119, Sync 43, UI 60). After the HTML credential page and its tests were removed (commit 01ee448) the suite is **321 tests, 0 failures** (Integrity 10, Core 43, Search 48, Crypto 119, Sync 37, UI 61, VaultCli 3) across crypto, integrity, sync, search, headless UI, and the CLI.

---

## What was verified as sound

- **Cryptography follows the documented Cryptomator format 8** (verified against
  the published spec), so no custom cryptography is trusted: scrypt KEK
  (N=2²⁰, r=8, p=1), AES Key Wrap for the masterkeys, AES-GCM file content in
  32 KiB chunks with per-chunk AAD binding the chunk index and header nonce,
  AES-SIV for names/dir-IDs, and a masterkey-signed vault-config JWT.
- **Constant-time comparisons** for the version MAC, config signature, and SIV
  synthetic IV; **key material is zeroized** (KEK, content keys, masterkey
  copies, `VaultKeys` on dispose).
- **Tamper/downgrade caught at unlock**: the vault config signature, format,
  cipher, and key-id are verified immediately after unwrapping the keys.
- **No injection / traversal / XXE reachable**: FTS5 queries are fully quoted,
  path segments reject `.`/`..` and are encrypted before touching the disk,
  and the OOXML XML reader disables DTDs and external resolution.

## Findings fixed in this pass

| # | Severity | Area | Fix |
|---|---|---|---|
| 1.3 | Low | Vault config JWT | Verify with the HMAC named by `alg` (HS256/384/512); still rejects any other alg. Zeroize the raw-masterkey copy after signing/verifying. |
| 2.1 | Medium | Integrity verify | A document that fails to open/decrypt is reported **corrupt** and the scan continues, instead of aborting the whole VERIFY. |
| 3.1 | Medium | Text extraction | Bound OOXML decompression (64 MB/entry, 128 MB total) to defeat a zip-bomb document; degrades to index-by-name-only. |
| 3.2 | Low | Text extraction | Cap PDF pages scanned (5000) to bound a hostile huge-page-count PDF. |
| 4.1 | Medium | Host / OPEN | Sanitize the (decrypted) document name to a safe leaf and confirm the OPEN temp path stays inside the working directory (blocks traversal, absolute paths, and Windows reserved device names). |
| 5.1 | Medium | Supply chain | Dependabot for NuGet + GitHub Actions (SHA-pins actions, keeps deps current). |

Due diligence also: **zero vulnerable packages** (incl. transitive), tree is
`dotnet format`-clean, safe in-minor dependency bumps applied, container SDK
image confirmed current, and a pre-commit hook (secret scan + format) added.

---

## Round 6 — red/blue cycle (2026-11-13)

A red/blue pass over the surfaces added since the last review — KDBX
import/export, the update engine's filesystem behavior, and the deployment
scripts. Method: enumerate attack vectors against the actual code, verify
each in source, fix, then exercise the fix with adversarial tests. Findings
fixed with tests:

| # | Severity | Area | Finding → Fix |
|---|---|---|---|
| 6.1 | Medium | KDBX import | The KDF runs **before** the file is authenticated, and attacker-chosen parameters were unbounded (`iterations`/`memory`/`parallelism`/KDBX3 `TransformRounds` could freeze the importer for hours or OOM it) → caps enforced before execution: Argon2 ≤ 2 GiB memory, ≤ 64 passes, ≤ 64 parallelism; AES-KDF ≤ 10M rounds. |
| 6.2 | Low | KDBX import | Unbounded pre-authentication allocations (header TLV fields, VariantDictionary values, HMAC block stream total, XML entry count) → bounded (16 MiB / 1 MiB+1024 entries / 1 GiB / 100k). Decompression was already capped at 128 MiB. |
| 6.3 | Low | KDBX import | The picked `.kdbx` was read into memory with no limit → 512 MiB bounded read in the UI. |
| 6.4 | Medium | Source scanning | Symlinks/junctions planted inside a source folder were followed: a planted link could pull files from **outside** the source into the archive, or create traversal cycles (DoS) → reparse points are skipped during enumeration and again per file. |
| 6.5 | Low | Size policy | No per-file size policy: a multi-gigabyte source file (or a link to one) would be hashed for hours and could exhaust the drive → 2 GiB per-document cap in the scanner and the single-file add path. |
| 6.6 | Medium | Deployment | `setup-drive.ps1` re-deploys nested the Linux payload one level deeper each time, and the copied `START-LINUX` launcher pointed at the build machine's artifacts layout (broken on the stick) → payload copied as contents; launcher generated for the drive layout. |
| 6.7 | Low | Estate letter | Letter saves did not update the archive manifest → VERIFY ARCHIVE reported the letter as an "unexpected" file; manifest is now kept in sync. |

Adversarial tests added: `KdbxHardeningTests` (fast-rejection of hostile KDF
parameters and oversized structures), `VaultPathHardeningTests` (traversal
rejection and plaintext-never-on-disk, re-verified), `SourceScannerHardeningTests`
(real symlink and sparse-oversized-file scenarios in the Linux container).

---

## Round 7 - post-0.5.0 audit (password manager, KDBX, UI)

An internal re-review of everything added since round 6: the KDBX codec
(`src/EmergencyArchive.Crypto/Kdbx/`), `KdbxCredentialMapper`, the password
manager view models, and the file-picker code in `MainWindow.axaml.cs`. Method:
read each source file against the classes of issue catalogued above (injection,
traversal, decompression bombs, unsafe XML, secret handling, timing-safe
comparison) plus the self-implemented crypto. It is a code read plus targeted
tests, not an independent audit.

Fixed, each with a test in `KdbxAuditHardeningTests` unless noted:

| # | Severity | Area | Finding -> Fix |
|---|---|---|---|
| 7.1 | Low | KDBX parsing | `KdbxReader.Require` computed `Position + count` in `int`; a hostile length near `int.MaxValue` overflowed, skipped the bounds check and escaped as `ArgumentOutOfRangeException` instead of the documented format error -> check rewritten as `count > length - Position`. |
| 7.2 | Medium | KDBX import | Malformed input could escape as arbitrary framework exceptions (bad base64 in a protected value, wrong-length IV, corrupt gzip, BouncyCastle cipher errors). The UI only catches `KdbxException` and I/O errors, so a hostile `.kdbx` could crash the import task -> `KdbxCodec.Read` now maps these to `KdbxFormatException`, base64 errors are mapped at the source, header IV length is validated (12 or 16 bytes), and an out-of-memory during a very large (but in-cap) Argon2 allocation becomes a clear error. |
| 7.3 | Medium | KDBX export | A control character (for example U+0001 in a pasted note or password) made the XML writer throw, so the whole export failed with an unhandled exception -> characters XML 1.0 cannot carry are dropped, as KeePass does. **Judgment call:** this is lossy for such a character; the alternative is to fail with a message. |
| 7.4 | Low | Export (UI) | `OpenWriteAsync` on an existing larger file is not guaranteed to truncate on every storage provider, which could leave a stale tail (a corrupt `.kdbx`, or old plaintext after a document export) -> the stream is truncated before writing. UI-only change, not covered by an automated test (the picker is not testable headless). |
| 7.5 | Medium | Search indexing (HTML) | The tag-stripping regexes in `DocumentTextExtractor.ExtractHtml` had no match timeout. 8 MiB of unterminated `<` took about 24 s of CPU per file, so a hostile HTML document could stall indexing -> a 2 s regex timeout; the timeout falls into the existing catch-all and the file is indexed by name only. Test: `Html_PathologicalMarkup_IsBoundedInTime` in `DocumentTextExtractorTests`. |
| - | - | XML / bombs | Re-verified, no change: DTDs prohibited and no resolver (new tests cover an external-entity and an entity-expansion payload), gzip output capped at 128 MiB, block stream at 1 GiB, 100k entries. |
| - | - | Timing | Re-verified: every MAC, hash, header HMAC, SIV tag and config signature comparison uses `CryptographicOperations.FixedTimeEquals`; the only `SequenceEqual` is on public UUID constants. |

Checked and found sound: the app has no CSV export (so no formula injection),
KDBX group and attachment names never become file paths (attachments are not
imported), the document-OPEN temp path is sanitized and its directory removed on
exit (finding 4.1), clipboard secrets clear after 30 seconds, password fields
are masked by default, and no log call includes a secret. Argon2, Salsa20 and
ChaCha20 come from BouncyCastle (MIT); RFC 5297 SIV, RFC 9106 Argon2 and
ChaCha20 is cross-checked against a reference implementation in the test suite. No GPL
dependency; zero vulnerable packages across 15 projects.

Document extraction (read in this round, since it parses hostile files):
`OoxmlTextExtractor` uses `DtdProcessing.Ignore` with no resolver (undefined
entities are not expanded), caps decompressed bytes at 64 MiB per part and
128 MiB in total, and stops at the character cap; reviewed, no change. HTML
extraction: raw input is capped at 8 MiB and tags are stripped by regex (no
HTML parser, no script execution); the regex time bound is finding 7.5. PDF
extraction (PdfPig) caps pages at 5,000 and characters at the index cap, and
any exception is caught and turns into name-only indexing; PdfPig internals
(object streams, filters) were not reviewed and its memory use on a hostile PDF
is not bounded by this code, which is listed as residual risk.

Test coverage note: `KdbxCodec.Read` maps `ArgumentException`,
`FormatException`, `InvalidDataException`, `CryptographicException`,
`OverflowException`, `IndexOutOfRangeException`, BouncyCastle `CryptoException`
and `OutOfMemoryException` to `KdbxFormatException`. Tests exercise overflowing
lengths, bad base64, wrong IV length and the XML payloads. Corrupt gzip,
BouncyCastle errors, wrong seed/key lengths and the out-of-memory mapping are
mapped but have no dedicated test.

Not fixed, kept as residual risk (see below): .NET strings holding passwords
cannot be zeroized; decrypted KDBX XML and parsed entries stay in managed memory
until collected; the plaintext document export has no guard against being saved
inside the archive folder; KDBX import is password-only (no key files).

---
## Residual risk — what this does NOT protect against

Being direct about the limits is part of the security posture (see also
[THREAT-MODEL.md](THREAT-MODEL.md)):

- **The password is the only secret.** Anyone who obtains the drive can attack
  the vault **offline**, bypassing the app entirely. The 5-second in-app pause
  is anti-hammering only — it is **not** a security boundary. Strength rests
  entirely on password length and the scrypt cost parameters. A weak password
  will eventually fall. **There is no password recovery.**
- **A compromised host computer defeats the archive.** Malware, a keylogger, or
  another admin user on the machine can capture the password as you type it or
  read decrypted documents from memory or from the temporary files created when
  you **OPEN** a document. Opening also leaves normal host traces
  (recent-files, thumbnails). Prefer a computer you trust; the app warns on OPEN.
- **Windows executables are unsigned.** Users will see a SmartScreen
  "unknown publisher" warning; a signing certificate is required to remove it
  (shown in the user guide with a screenshot, `reference_images/windows-smartscreen-run-anyway.png`; declined for now for a two-user app — see `BACKLOG.md`, "Release trust /
  anti-tamper options"). The *download* is verifiable though: every release
  publishes `SHA256SUMS.txt` and a build-provenance attestation for each
  package (`gh attestation verify <file> -R <owner>/<repo>`).
- **Secrets in managed memory.** Passwords typed into the app, the KeePass file
  password, and decrypted KDBX XML are .NET strings and arrays. Derived keys and
  buffers are zeroized where the code owns them, but strings are immutable and
  cannot be wiped, so a memory dump of a running session can contain them. The
  KeePass export (`.kdbx`) and the document export (plaintext) both leave the
  encrypted vault by design; nothing stops saving them inside the archive folder
  or a synced directory.
- **Clipboard.** Copied secrets are cleared after 30 seconds, unconditionally
  (this can erase something the user copied afterwards), and clipboard history
  (Win+V) can keep a copy that the app cannot remove.
- **KeePass import and export limits.** The importer accepts Argon2 memory up
  to 2 GiB before the file is authenticated, so a hostile file can make a
  low-RAM machine run out of memory (reported as an error, not a crash). Import
  is password-only. The exported `.kdbx` is only as strong as the password
  chosen for it, since the file can be attacked offline. Importing the same file
  twice creates duplicate entries (usability, not security). Export drops
  characters that XML 1.0 cannot carry.
- **Document parsing.** PDF text extraction uses a third-party parser whose
  internals were not reviewed; hostile PDFs are bounded by page and character
  caps and a catch-all, not by a memory or time limit.
- **Tamper detection is after the fact.** The app detects a corrupted/tampered
  vault (authentication fails; VERIFY reports it) but cannot prevent someone
  with drive access from destroying or replacing data. Keep multiple replicas.
- **Metadata is not hidden.** The Cryptomator format encrypts file names and
  contents, but the number of files, their approximate sizes, and the directory
  structure shape are observable to someone with the drive.
- **This review is internal.** It reduces risk and documents assumptions; it is
  not an independent cryptographic audit or penetration test.

## Recommended next steps (not yet done)

- Code-sign the Windows build (removes SmartScreen; a signing step is stubbed in
  `release.yml`). Decision (2026-11-14): declined for now — see `BACKLOG.md`.
- ~~Add build-provenance attestation to releases so downloads are verifiable.~~
  **Done** (round 6 follow-up): releases publish `SHA256SUMS.txt` and a
  Sigstore build-provenance attestation per package.
- Commission an independent third-party security audit before promoting to a
  `1.0.0` "rely on this" release.
