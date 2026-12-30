# Architecture

Status: living document, current as of v0.5.0 (Phases 0-7 and the password manager are implemented). Update it with each change.

## Stack

- .NET 10 (LTS), C# — self-contained executables so target computers need no
  preinstalled runtime (spec §4).
- Avalonia UI — one codebase for Windows 11 and Linux x64.
- SQLite + FTS5 — embedded full-text search; no server of any kind (spec §8).
- The encrypted vault is an established open-source format (evaluation in
  [CRYPTOGRAPHY.md](CRYPTOGRAPHY.md)); no custom cryptography, ever (spec §5).

## Projects (spec §27)

| Project | Responsibility |
|---|---|
| `EmergencyArchive.UI` | Avalonia front-end: Emergency Mode (read-only search) and Setup Mode |
| `EmergencyArchive.Core` | Domain model: archive identity/versioning, categories, shared abstractions |
| `EmergencyArchive.Crypto` | Vault integration + password policy; delegates to established formats. Also the KeePass (KDBX) codec in `Kdbx\` (self-implemented on BouncyCastle, MIT) |
| `EmergencyArchive.Search` | FTS5 index (in-memory SQLite while unlocked, persisted encrypted inside the vault), document text extraction (PDF/TXT/MD/DOCX/XLSX/PPTX/HTML), safe query building. Composes Crypto (index persistence) and Integrity (hashing). |
| `EmergencyArchive.Sync` | Source scanning, change detection, transactional update staging (spec §14). Also the credential model and store, and the KDBX mapper |
| `EmergencyArchive.Integrity` | SHA-256, manifest, and archive verification (spec §15–16) |

Tools (not shipped on the drive except VaultCli): `tools\VaultCli` (owner CLI),
`tools\CaptureScreens` (documentation screenshots), `tools\ExportCredentialPage`
and `tools\playwright` (credential HTML page scaffold).

Dependencies point inward: UI → Core; feature projects → Core; Core depends on
nothing in the solution.

## Key flows

### Update engine (Phase 3 — implemented)

```text
scan sources (spec §13: exclusions *.tmp, ~$*, Thumbs.db, .DS_Store…)
   → SHA-256 every source file → diff against manifest (SyncPlan)
   → apply added/changed with staged (temp + atomic move) writes
   → apply deletions → write new manifest LAST (commit marker)
   → apply the plan to the FTS5 index incrementally
```

- Interrupted update: the previous manifest stays the commit marker; the next
  update re-plans from it and re-applies changes idempotently (spec §14).
- The manifest (spec §15) lives encrypted in the vault at
  `manifest/archive-manifest.json` and carries the archive version
  `YYYY.MM.DD.sequence` (spec §18) and per-file SHA-256.
- Verify Archive (spec §16) re-hashes every document, reports valid / corrupt
  / missing / unexpected files and stale index entries, and only then reports
  HEALTHY.

### Setup Mode (Phase 4 — implemented)

The SETUP button (owner only, after unlock) opens the administration screen:

- Dashboard: archive id/version, document count, logical size, free drive
  space, last update, and the integrity status.
- UPDATE ARCHIVE: runs the Phase 3 engine with live progress, then applies
  the plan to the search index incrementally and refreshes the browse list.
- VERIFY ARCHIVE: re-hashes every document against the manifest and reports
  corrupt / missing / unexpected files plus stale index entries.
- REBUILD SEARCH INDEX: full index rebuild (spec §24 recovery path).
- Sources: add via folder picker / remove; stored encrypted in the vault.
- Change password: re-encrypts the masterkey file (policy-validated, atomic
  write). Applies to this replica — repeat on every replica (spec §17).
- Export recovery instructions: refreshes `public\RECOVERY-INSTRUCTIONS.txt`.

### Password manager (implemented)
```text
Setup card 6 → OPEN PASSWORD MANAGER → CredentialViewModel (search, add/edit/delete, clear all)
   → CredentialStore → credentials/credentials.json (encrypted inside the vault)
IMPORT: pick .kdbx → KeePass password → KdbxCodec.Read (KDF off the UI thread) → KdbxCredentialMapper.Import → merge
EXPORT: pick save path → new .kdbx password → KdbxCredentialMapper.Export → KdbxCodec (KDBX 4) → file
```
- Credentials use our own small JSON model, stored as one encrypted vault file
  and excluded from document browse and search. KeePass (KDBX 3.1/4.x read,
  KDBX 4 write, password only) is the interchange format, not the store.
- Secret values are masked by default; copied values are cleared from the
  clipboard after 30 s. The activity log records actions and counts, never
  values.
- An exported `.kdbx` leaves the vault by design (see THREAT-MODEL.md).

### Replica management (Phase 6 — implemented)

```text
replica inspection:  vault + manifest → ArchiveId, version, revision,
                     content hash (SHA-256 over sorted entries), counts
comparison:          same ID? → newer / in-sync / diverged (same version,
                     different content hash) / different archives
drive marker:        .emergency-archive-drive.json refreshed on every update
```

- Every manifest commit increments a monotonic **revision** and carries a
  **content hash**, so two drives of the same archive can be compared
  objectively — including divergence detection when both were updated from
  different sources at the same revision.
- `VaultCli replica <vault>` inspects one drive; `VaultCli replicas <v1>
  <v2> …` compares several with a single password prompt.
- The Setup dashboard shows the archive revision (spec section 12/17).

### Operational log (Phase 4/§20 — implemented)

```text
every operation → OperationLog.Append(category, message)
   ├─ shown live: Setup Mode "Activity log" (newest first)
   └─ persisted: logs/operations.log, encrypted inside the vault (spec §20)
```

- Bounded to the newest 500 entries; written through the same staged
  encrypted-file pipeline as documents.
- Red lines (spec §20): no passwords, no key material, no extracted document
  text, no raw search queries — events only ("Update committed: version …",
  "Search performed: 3 result(s)", "Document opened on host: …" with the
  host-trace caveat).
- VaultCli writes the same log for update/verify runs.

### Search (Phase 2 — implemented)

```text
unlock → index file present in vault?
   ├─ yes → decrypt index rows → in-memory SQLite → rebuild FTS5 → ready
   └─ no  → extract text per document (PDF/TXT/MD/DOCX/XLSX/PPTX/HTML)
            → hash (SHA-256) → store rows → rebuild FTS5 → encrypt & persist
query → Fts5Query.Sanitize (quoted prefix terms) → FTS5 MATCH
      → results with snippets, ordered by rank
```

- The plaintext index exists ONLY in memory while unlocked; the persisted
  index is a single encrypted vault file `index/search.index` (spec §9).
- A damaged index file is silently rebuilt from the documents — the index is
  disposable, documents are authoritative (spec §24).
- Text extraction is best-effort and capped; unreadable documents are indexed
  by name only. Categories default to the top-level folder (spec §10).

### Unlock (Phase 1/2 — implemented)

```text
Launch → single password prompt (5 s interval between attempts, spec §19)
       → scrypt KEK → AES-KW unwrap masterkeys → verify signed vault config
       → open vault → list documents (decrypted names)
       → load/build FTS5 search index in memory → Search UI (read-only)
```

One password, once (spec §5). Emergency Mode is read-only (spec §22); all
mutation happens in Setup Mode. OPEN exports a decrypted copy to a per-session
temp folder (removed on lock) and warns about host traces (spec §11/§23).

### Update (Phase 3, spec §14)

```text
scan sources → diff against manifest → SyncPlan (added/changed/deleted)
→ stage into vault → extract text → update FTS index → hash (SHA-256)
→ verify → commit (atomic)   |   verify fails → roll back
```

Interrupted updates recover the last committed state; the known-good archive
is never at risk mid-update.

### Verification (spec §16)

Every document re-hashed and compared to the manifest, plus index/vault
consistency. HEALTHY is only ever reported from a completed successful run.

## Invariants

1. The search index and all temporary plaintext live **inside** the encrypted
   vault (spec §9) — never in a public area of the USB.
2. Documents are authoritative; the search index is disposable and rebuildable.
3. Passwords/keys are never logged, persisted, or passed via command line
   (spec §19); secrets are cleared as soon as possible.
4. Every release ships with a CycloneDX SBOM and updated recovery instructions.
