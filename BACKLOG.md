# Backlog

Working list of everything open after the 2026-release documentation, security,
CI, and drive-rebuild audit (see `.agents/tasks/audit/*.md` for the full
reports). Each item names its source so the reasoning is traceable. Items are
removed when closed, not left checked forever — check `git log` for history.

Priority: **P1** blocks or risks correctness/security · **P2** real gap, no
urgency · **P3** polish / nice-to-have / explicitly deferred.

---

## P1 — verification gaps (must close before calling 0.5.x "done")

- [x] **The 7 manual GUI checks are now an automated walkthrough**:
      `ScenarioFullWalkthroughTests` (tests/EmergencyArchive.UI.Tests) boots the
      real MainWindow under Avalonia.Headless on a scratch vault with fake data
      and asserts: create archive; wrong-password rejection and unlock; add a
      document and find it by name and by content; add a credential (site,
      username, password, extra fields), long values intact in the model and
      copy value (NOT asserted on screen, see the ellipsis item below),
      Reveal/Hide toggles, card list unclipped and scrollable; lock/unlock persistence;
      import of an in-test generated `.kdbx` (entry count and field values);
      VERIFY reports HEALTHY and the vault re-opens. Runs unattended in CI.
  - [ ] **Still needs a human eye (not automatable):** visual polish on a real
        display (colors, spacing, font rendering), the KDBX import progress
        bar's look (the busy flag is asserted, not the animation), and a launch
        of the shipped `D:\START-WINDOWS.exe` itself. The on-drive exe cannot be
        driven unattended (a GUI process cannot be keyboard-driven headlessly
        from a script, and launching it can raise SmartScreen), so no on-drive
        smoke run was done; one manual launch of the rebuilt drive remains.
        `VaultCli verify D:\vault` is scriptable and stays a drive-rebuild step.
- [ ] **Long credential values are ellipsized on screen** (MainWindow.axaml
      uses `TextTrimming="CharacterEllipsis"` on value text, e.g. MaxWidth 340).
      The full value is stored and copied intact, but a revealed value wider
      than the column is cut visually. Decide: wrap, tooltip, or accept. The
      walkthrough asserts the model/copy value only; add an on-screen width
      assertion once the display is decided. (Source: walkthrough review.)
## Resolved (kept briefly for traceability)

- [x] **setup-drive.ps1 -SkipVault created an empty ault\.** Fixed in
      004533.
- [x] **VaultCli create --password-stdin crashed on a single-line password.**
      Fixed in 604602; it now fails cleanly when the confirmation line is
      missing.
- [x] **erify reported "Unexpected: 1" after a CLI put: resolved as a bug,
      fixed in 92449d.** Not expected behavior. put wrote only the
      encrypted file and never added a manifest entry or search-index entry,
      which the app's Add file(s) and SAVE LETTER flows do. erify was right
      to flag it, and update did not repair it (it rebuilds the manifest from
      source folders plus existing Manual entries). put now records a Manual
      manifest entry and indexes the document. Covered by PutVerifyTests.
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
