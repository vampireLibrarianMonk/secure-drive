# Backlog

Working list of everything open after the 2026-release documentation, security,
CI, and drive-rebuild audit (see `.agents/tasks/audit/*.md` for the full
reports). Each item names its source so the reasoning is traceable. Items are
removed when closed, not left checked forever — check `git log` for history.

Priority: **P1** blocks or risks correctness/security · **P2** real gap, no
urgency · **P3** polish / nice-to-have / explicitly deferred.

---

## P1 — code correctness

- [ ] **`setup-drive.ps1` creates an empty `vault\` even with `-SkipVault`.**
      The script's own stated contract is "no `vault\` by design" when that
      flag is passed. (Source: Part B report, drive-rebuild step.)
- [ ] **`VaultCli create --password-stdin` crashes on a single-line password.**
      Needs two lines today; one line throws an unhandled
      `InvalidOperationException` in `PromptPassword`/`ReadKey` instead of a
      clean error message. (Source: Part B report.)

## P1 — verification gaps (must close before calling 0.5.x "done")

- [ ] **Run the 7 manual GUI checks on the rebuilt D: drive** (never executed
      by the audit — it cannot drive a GUI): create archive, SETUP → SAVE
      LETTER, add a document + search for it, lock/unlock + wrong-password
      rejection, add a password-manager entry (check long values aren't
      truncated and the list scrolls), import a throwaway `.kdbx` (check entry
      count/fields/progress bar), then `VaultCli verify D:\vault` clean.
      (Source: Part B report, "the user must verify by hand".)
- [ ] **Root-cause the `verify` "Unexpected: 1" after a CLI `put`.** Probably
      expected (the CLI doesn't write the index entry the app writes), but
      not confirmed — did not check whether `update` then `verify` clears it.
      (Source: Part B report.)

## P2 — documentation

- [ ] **Re-verify the stated limits in USER-GUIDE.md**: "2 GB per file" import
      cap and "8 GB or larger" stick recommendation — confirm against the
      actual importer code rather than leaving them as unverified prose.
      (Source: Part A report, open question 3.)
- [ ] **Decide the fate of the credential HTML export page**
      (`CredentialPageBuilder`, `tools/ExportCredentialPage`,
      `tools/playwright`): finish and expose it as a real export option, keep
      it as an internal scaffold (and say so more prominently), or remove it.
      Currently dormant code with its own test suite but no UI entry point.
      (Source: Part A report, open question 7.)
- [ ] **TODO.md scope**: it currently holds two deep-dive tracks (Avalonia 12,
      release trust) — decide if that's its permanent shape or if those should
      move to GitHub issues / a dedicated roadmap doc. (Source: Part A report,
      open question 1.)
- [ ] Capture `windows-smartscreen-run-anyway.png` for USER-GUIDE Part 4.
      **Attempted 2026 post-audit: SmartScreen did not show the dialog on the
      current network** (reputation check answered or failed open before the
      poll window closed); `tools/CaptureScreens/capture-smartscreen.ps1`
      correctly detected this, stopped the unexpectedly-launched app, and
      cleaned up. Retry later or on a different network. (Source: Part A
      report, reference_images/README.md checklist; retried per this backlog
      entry's creation.)
- [ ] Decide the one-page-quick-card vs. long-guide structure question for
      USER-GUIDE.md (it's long for a first-timer). (Source: Part A report,
      open question 5.)
- [ ] Confirm the README release-command example should stay `v0.2.0` (an
      illustrative example) or change to a generic `vX.Y.Z`. (Source: Part A
      report, open question 6.)
- [ ] Real Linux-desktop first-use walkthrough has never been performed by a
      human (only Docker + code review back it). (Source: Part A report, open
      question 9.)

## P2 — security residual risks (already documented, tracked here for follow-up)

These are recorded with full honesty in `docs/SECURITY-REVIEW.md` and
`docs/HARDENING.md` already; listed here only so they aren't forgotten:

- [ ] Add dedicated tests for the KDBX exception-mapping edge cases that are
      currently mapped in code but untested: corrupt gzip, BouncyCastle
      `CryptoException`, wrong seed/key length, and the OOM path in
      `KdbxCodec.Read`. (Source: Part C report, "Test coverage gap".)
- [ ] Consider whether KDBX import should support key files (currently
      password-only). (Source: Part C report, residual risk list.)
- [ ] Consider bounding or warning on the pre-authentication Argon2 memory
      ceiling (currently up to 2 GiB before the password is even verified).
      (Source: Part C report, residual risk list.)
- [ ] Consider de-duplicating repeated KDBX imports of the same entries
      (usability, not a security defect). (Source: Part C report.)

## P3 — deferred by explicit decision (tracked in TODO.md, not duplicated here)

- Avalonia 11 → 12 migration — deferred, full checklist in `TODO.md`.
- Release-trust Option 2 (signed release manifest + in-app "Verified intact"
  banner) — not started, full design analysis already in `TODO.md`.
- Code signing — explicitly declined for now (cost vs. two-person user base),
  revisit if the user base grows. Documented in `TODO.md`.

---

## Closed this audit cycle (for context, not action)

- CI quality gate (format + secret scan + dependency vulnerability audit) now
  blocks every push/PR — `f133423`.
- Security audit round 7: 5 fixes (KDBX reader overflow, exception-mapping
  gaps, XML-export sanitizing, export truncation, HTML-regex timeout) —
  `13207a8`, `566cdac`, `4381270`.
- Documentation audit: test counts reconciled, KDBX import/export documented
  in USER-GUIDE Part 7, stale "Phase 0" / "coming soon" language removed,
  several factual doc bugs fixed — `55c9d25`.
- D: drive wiped and rebuilt from current source (`55c9d25`); hashes verified,
  scratch VaultCli checks passed, credential/KDBX unit tests passed — `281e895`.
