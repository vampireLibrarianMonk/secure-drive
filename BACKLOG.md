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
- [x] **New-user backup guidance written** (USER-GUIDE Part 8, README.txt echo in `scripts/new-usb.ps1`). Open: tone/cadence, and whether the estate-plan letter (a C# template in `SetupViewModel.Estate.cs`) should get a "copies live at:" line.
- [x] **Stated limits verified**: 2 GB per file is enforced (`SourceScanner.MaxScanFileBytes`; larger files are skipped on import). "8 GB" has no code basis and is now worded as a suggestion. README release example is now `vX.Y.Z`.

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

- [x] **Credential HTML export page — removed.** The builder,
      its export tool, its Playwright tests and the design doc were
      deleted (dormant, no UI entry point, superseded by the native password
      manager + KDBX export). `tools/playwright/capture-releases.mjs` is kept.
      (Source: Part A report, open question 7.)
- [x] **TODO.md scope — decided.** Folded the two deep-dive tracks (Avalonia 12
      migration, release trust) into the P3 section of this backlog and deleted
      `TODO.md`, so there is one source of truth for open work. (Source: Part A
      report, open question 1; user direction.)
- [x] **Captured `windows-smartscreen-run-anyway.png` for USER-GUIDE Part 4.**
      Root cause of the earlier failures: the exFAT USB stick cannot store a
      Mark-of-the-Web (alternate data streams are unsupported), so SmartScreen
      never fires for an exe launched *from the drive* — the automated
      `capture-smartscreen.ps1` path could never reproduce it. The real warning
      only appears for an internet-downloaded copy on an NTFS volume. Captured
      by publishing a fresh Release build, applying ZoneId=3 to a copy on an
      NTFS folder, and launching it; the dialog showed the real
      `START-WINDOWS.exe` / "Unknown publisher" and was snipped manually. Image
      committed; USER-GUIDE placeholder replaced; catalog box ticked. (Source:
      Part A report, reference_images/README.md checklist.)
- [x] **One-page-quick-card vs. long-guide structure — decided and done.**
      Chose an inline "In an emergency — read this first" 5-step quick
      reference at the very top of USER-GUIDE.md (before Part 1), linking to
      the detailed Part 6, rather than a separate file. Rationale: the on-drive
      README.txt already gives an heir the concise steps, so a new on-drive
      file would duplicate/need-syncing; the real gap was the long online guide
      mixing owner-setup and emergency-use. This splits the two audiences with
      zero new files and no sync burden. (Source: Part A report, open
      question 5; user direction to proceed.)
- [ ] Real Linux-desktop first-use walkthrough has never been performed by a
      human (only Docker + code review back it). Owner intends to do this
      eventually; keep open until a manual Linux run is recorded. (Source:
      Part A report, open question 9; owner direction.)
  - **Why Docker isn't enough:** the existing Docker path runs the *test
    suite* headless. Avalonia is a GUI app and needs a display server, so a
    headless container cannot exercise the real first-use click-through. A
    human needs a desktop.
  - **Distros to cover (owner request):** one Ubuntu-family and one
    RHEL-family. Note: Red Hat Enterprise Linux itself needs a paid
    subscription (free only via the Developer program), so use a
    binary-compatible RHEL stand-in — **AlmaLinux** or **Rocky Linux** (or
    **Fedora** as the upstream) — unless a real RHEL entitlement is available.
  - **Environment options, lightest to heaviest (pick one when doing the run):**
    1. **WSL2 + WSLg (Windows host).** Lightest; runs real Linux GUI apps on
       Windows with no VM. Ubuntu is one `wsl --install` away and gives a true
       display for the app. Covers the Ubuntu side only — WSL is Debian/Ubuntu
       flavored, not representative of RHEL.
    2. **Desktop VM** (Hyper-V, already on Win 11 Pro, or VirtualBox). Download
       a desktop ISO (~3-5 GB each): Ubuntu Desktop LTS, and AlmaLinux/Rocky or
       Fedora Workstation for the RHEL side. Install, then run the
       self-contained `linux-x64` build from `scripts/publish.ps1` (no host
       .NET needed) via `START-LINUX`. Closest to a real user without extra
       hardware.
    3. **Live USB / bare metal.** Most faithful (real GPU, real udev/USB mount
       behavior for the exFAT stick), heaviest to set up. Worth doing once
       before 1.0 if the stick's mount/permission behavior on Linux matters.
  - **What to actually verify in the run:** `START-LINUX` makes the binary
    executable and launches; CREATE YOUR ARCHIVE → unlock → add a document →
    search → password manager all work; the exFAT stick mounts and the app
    reads/writes `vault/` on it; fonts/rendering are legible. Record the result
    (distro, version, pass/fail per step) and attach a screenshot or two to
    close this item.
  - **Orchestrator note:** downloading OS images / building VMs is a host-level
    setup the owner should green-light per path; agent can script the chosen
    option (e.g. `wsl --install`, or publish + copy the linux build) once the
    owner picks one.
  - **START HERE (decided):** the owner will run this on a **real Ubuntu
    machine** using a Kiro instance on that box — real hardware, real desktop,
    real USB mount, which beats any VM/WSL stand-in. The Ubuntu-side Kiro
    should:
    1. Clone/pull this repo on the Ubuntu box.
    2. Build the Linux app from source (needs the .NET 10 SDK) or run the
       self-contained `linux-x64` publish: `scripts/publish.ps1` produces
       `artifacts/publish/linux/EmergencyArchive.UI/*` plus a `START-LINUX`
       launcher; copy those to the exFAT stick's root/`app/` as the deploy
       hints in that script describe. No host .NET is needed to *run* the
       self-contained build.
    3. Insert the EMERGENCY exFAT stick, launch via `START-LINUX` (it `chmod +x`
       the binary first, since exFAT drops the execute bit).
    4. Walk the first-use path on the GUI: CREATE YOUR ARCHIVE → set password →
       add a document → search → open the password manager. Confirm the app
       reads/writes `vault/` on the mounted stick and that text/fonts render
       legibly.
    5. Record distro + version and pass/fail per step, drop a screenshot or two
       into `reference_images/` (or a note under `.agents/tasks/`), and check
       this item off. If anything fails, capture the error and open a bug item.
    - RHEL-family coverage (AlmaLinux/Rocky/Fedora) stays a *later, optional*
      follow-up; the Ubuntu run is the one that closes the core gap.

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
- [ ] **FRB-1 - Quantum and AI future reference (review item, no code change).**
      Re-read the single dedicated paragraph in
      [docs/SECURITY-WHITEPAPER.md section 6](docs/SECURITY-WHITEPAPER.md#6-quantum-computing-and-ai-future-reference-backlog)
      at each release, and act only on its listed triggers: NIST guidance to
      change symmetric key sizes or hashes, a Cryptomator or KeePass format
      revision with post-quantum or larger-key options, any public-key feature
      added to the app, or a credible public result against AES-256, scrypt or
      Argon2id. The app is classical, not post-quantum, by owner decision.
- [ ] **WP-1 - KeePass/KeePassXC round-trip test for the Argon2id export.**
      The cited KeePass page lists Argon2d only, while KdbxCredentialMapper$nl      says KeePass and KeePassXC open the Argon2id export. Open an export in both
      apps and record the result ([docs/SECURITY-WHITEPAPER.md section 9](docs/SECURITY-WHITEPAPER.md#9-code-versus-documentation-notes-for-the-owner), item 4).
- [ ] **WP-2 - Owner decision: ceiling on scrypt parameters at unlock.**
      VaultMasterkeyFile.Unlock rejects only N<2 or r<1, so an edited
      masterkey.cryptomator can force a long or memory-heavy unlock. Decide
      whether to add an upper bound (white paper section 9).

## Phase 2 — "What to gather" app follow-up (docs lead, app follows)
Source: USER-GUIDE section "Before you add anything — what to gather" and the
notes in `.agents/tasks/what-to-gather/` (research and wargame). The guide
covers all of this today; the app does not yet. Category source of truth is
`DocumentCategories.Default` (`src/EmergencyArchive.Core/DocumentCategories.cs`).
- [ ] **Add in any order, with an amicable "done / still open" view.** Direction,
      not a spec. Let the owner add documents in whatever order they like, and
      show a calm progress view keyed to the same categories as the walkthrough
      (Emergency, Legal, Medical, Identity, Insurance, Financial, Property,
      Family, Education, Other). Wording should encourage ("3 of 10 started"),
      never nag. Rationale: the guide tells owners a partial archive beats none
      and to start with Emergency; the app should say the same thing.
- [ ] **Gap: final wishes and funeral plans have no category.** The guide says
      to file them under Legal or Emergency, where a survivor may not look.
      Recommend a "Final wishes" category.
- [ ] **Gap: digital accounts and devices have no category.** Device passcodes,
      email, two-step recovery codes and subscriptions. The password manager
      (Part 7) covers site logins only. Recommend a "Digital life" category with
      a prompt for recovery codes and device passcodes.
- [ ] **Gap: where things are kept** (safe, safe-deposit box, originals, spare
      keys). Recommend a "Where to find things" category or a guided note.
- [ ] **Gap: key contacts.** Today only a free-text note under Emergency.
      Recommend a structured "People to call" entry (name, role, phone).
- [ ] **Gap: pets and dependents.** Recommend a "Pets and dependents" category,
      or a prompt under Family.
- [ ] **Prompt only: subscriptions and automatic payments** (fits under
      Financial; no new category).
- [ ] **Tidy: category lists disagree.** `SetupViewModel.RecommendedFolders`
      lists 7 of the 10 categories (no Education, Emergency, Other). Align it
      with `DocumentCategories.Default` when the progress view is built.
## P3 — deferred by explicit decision

*(Moved here from the former `TODO.md`, which is now deleted — this is the
single source of truth.)*

### Avalonia 11 → 12 migration (deferred, not urgent)

On the stable **Avalonia 11.3.21** line: builds, full suite green, zero known
vulnerabilities. Dependabot is set to **hold** the Avalonia major
(`.github/dependabot.yml` ignores `Avalonia*` semver-major) because the
automated bump cannot build. Do this deliberately, on its own branch, with a
full test pass — not as an automated dependency bump.

- **Why the automated bump fails today:** Avalonia 12 removed the
  `Avalonia.Diagnostics` package; the project references it (Debug-only), so
  bumping the family to 12.x leaves `Avalonia.Diagnostics` with no 12.x
  version → unresolvable conflict (you cannot mix Avalonia majors). No code
  calls `Avalonia.Diagnostics` / `AttachDevTools()`, so dropping it is safe.
- **Checklist:** (1) remove the Debug-only `Avalonia.Diagnostics` reference
  from `src/EmergencyArchive.UI/EmergencyArchive.UI.csproj` and from
  `Directory.Packages.props`; optionally evaluate Avalonia's replacement
  DevTools. (2) Move all remaining `Avalonia*` packages
  (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Fonts.Inter`,
  `Avalonia.Themes.Fluent`, `Avalonia.Headless.XUnit`) to the same 12.x version
  as one set; confirm `Avalonia.Headless.XUnit` has a matching 12.x (the UI
  tests depend on it). (3) Work through the
  [Avalonia 12 breaking changes](https://docs.avaloniaui.net/docs/avalonia12-breaking-changes);
  re-check `MainWindow.axaml` and `Styles/AppStyles.axaml` (theme resource
  keys and selector syntax are common breakage). (4) Verify: build clean
  (warnings-as-errors on), full suite green via `scripts/build-in-docker.ps1
  -Action test`, `dotnet format --verify-no-changes` clean, manual click-through
  (unlock → search → setup → open/export → lock), vulnerable-package audit
  clean. (5) Ship: CHANGELOG, re-enable the Avalonia major in dependabot, bump
  VERSION + Directory.Build.props, tag, redeploy, re-publish.
- **Decide first:** do we want the in-app DevTools inspector after 12? If not,
  this is "drop Diagnostics + bump family + fix XAML" — contained. If yes, add
  the new DiagnosticsSupport tooling in step 1.

### Release trust / anti-tamper (researched 2026-11-14)

Goal: a downloader can tell a release is unadulterated, and SmartScreen/Defender
friction shrinks. `scripts/assemble-release.ps1` already ships `SHA256SUMS.txt`
+ provenance notes.

- **Option 1 — GitHub artifact attestations (DONE).** `actions/attest-build-
  provenance` on the two release ZIPs (landed in the round-6 supply-chain work
  with `id-token: write` + `attestations: write`); verification documented in
  the README "Verify your download" section
  (`gh attestation verify EmergencyArchive-<ver>-windows.zip -R vampireLibrarianMonk/secure-drive`).
  Sigstore-based; the strongest machine-checkable "unadulterated" proof.
- **Option 2 — in-app "Verified intact" banner via a signed release manifest
  (NOT started, still open).** Hash every released file into a manifest, sign
  it (Ed25519, key as a GitHub Actions secret), ship `manifest.signed`, embed
  the public key in the launcher; the launcher verifies files against the
  manifest before unlocking (green "Verified intact" / red "Modified"). Catches
  casual stick tampering — the realistic family-user threat. **Veracity limit
  (analyzed):** embedded hashes prove integrity, not authenticity — an attacker
  who rewrites the payload can also rewrite the embedded hash/key. Real trust
  anchors live elsewhere: the user comparing the published SHA256 at download
  over HTTPS, the OS checking an Authenticode signature (Option 3), or GitHub's
  transparency log (Option 1). So this banner is a visible layer **on top of**
  Option 1, never a replacement, and must stay advisory-only (offline you
  cannot distinguish "GitHub unreachable" from "deliberately blocked").
- **Option 3 — code signing (DECLINED for now).** Not worth ~$9.99/mo for a
  two-person app; it is the only thing that makes the SmartScreen "unknown
  publisher" dialog fade as reputation builds. Free/cheap OSS routes if this
  changes: SignPath Foundation (free for accepted OSS) or Certum Open Source.
  Revisit if the user base grows. Note: Defender has **zero** detections for
  the exe — the observed launch stall is the SmartScreen reputation check
  failing open, not a detection.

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
