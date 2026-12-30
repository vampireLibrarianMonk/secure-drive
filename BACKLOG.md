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
- [x] **Long credential values were ellipsized on screen.** Fixed: the
      username, password, and extra-field value TextBlocks in
      `MainWindow.axaml` now use `TextWrapping="Wrap"` instead of
      `TextTrimming="CharacterEllipsis"`, so a revealed long value shows in
      full (it was always stored and copied intact; this was display-only).
      Field-name labels still ellipsize, which is fine. 61/61 UI tests pass.

## P2 — documentation

- [ ] **New-user backup guidance in USER-GUIDE.md (direction, not new app
      features).** A first-timer is told to "copy documents in" but never told
      what to back up, how to make copies, or where to keep them. The app
      already has the backup mechanism (replica management + `VaultCli
      replicas`); this is a documentation gap, not a missing feature. Add a
      short "Part: Back up your archive" section to USER-GUIDE.md built on the
      existing tooling, plus a one-paragraph echo in the on-drive README.txt /
      the estate-plan letter so an heir sees it too.

      Research basis: the standard **3-2-1 rule** (3 copies, on 2 kinds of
      media, 1 kept offsite), adapted to this offline, single-password,
      no-cloud tool. The project's threat model already names "failure of one
      USB replica" and "physical destruction of every replica" as the risks
      and "multiple independent encrypted replicas" as the mitigation
      (`docs/THREAT-MODEL.md`), and the replica feature exists to compare them
      (`docs/ARCHITECTURE.md`: revision + content-hash comparison;
      `VaultCli replica/replicas`; the Setup dashboard shows the revision).

      Succinct steps to write into the guide (layman wording):
      1. **What to back up:** the whole USB stick. Because everything is one
         encrypted vault, "backup" = a second stick with the same contents,
         not picking individual files. (One stick is a single point of
         failure: lose it, drop it, or it wears out, and the archive is gone.)
      2. **How to make a copy (owner, periodically):** prepare a second stick
         the same way (Parts 1-3), then on the computer copy the whole drive's
         contents (`app\`, `vault\`, `public\`, the launchers, the marker
         file) onto the second stick with File Explorer. Each copy is fully
         usable on its own and opens with the same one password. Do this again
         after any big round of adding documents.
      3. **How many / where:** aim for **at least two sticks**, kept in
         **different physical places** (e.g. home + a relative's house or a
         safe-deposit box), so one fire/flood/theft cannot take them all.
         Since the vault is encrypted and there are no accounts, an offsite
         copy at a trusted relative's is safe to leave there.
      4. **Keep copies in step:** after updating one stick, re-copy to the
         others so they do not drift. To check which copy is newest or whether
         two have diverged, run `VaultCli replicas <d1>\vault <d2>\vault`
         (one password prompt), or read the **revision** number on each
         stick's Setup dashboard — higher revision = more recent.
      5. **The password is the other half of the backup.** A perfect stick is
         useless without the password, and there is no reset. Store the
         password separately from the sticks (a password manager, or paper in
         a safe), and make sure at least one trusted person can find it in an
         emergency — that is what the estate-plan letter is for.
      6. **What NOT to rely on:** do not count on a single stick, do not keep
         all copies in one drawer, and do not put the password on or with a
         stick.

      Decision for the user when writing it: how prescriptive to be about
      offsite location and cadence (tone/scope call), and whether to add a
      matching short note to the on-drive README.txt template in
      `scripts/new-usb.ps1`. (Source: user request + Part A gap; builds on
      existing replica feature, no new app functionality.)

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
