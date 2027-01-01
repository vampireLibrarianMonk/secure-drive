# EmergencyArchive.UI.HeadlessTests

GUI journey tests for the real `MainWindow`, run on Avalonia's headless platform
(no display needed). Unlike `EmergencyArchive.UI.Tests`, which mostly checks view
models, these tests act through the controls: they find each control by
`AutomationProperties.AutomationId`, click and type with real pointer and key
events, and assert what is rendered (text, visibility, list contents).

## Run

```powershell
& "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" test tests/EmergencyArchive.UI.HeadlessTests -c Release
```

The whole suite also runs with `dotnet test EmergencyArchive.slnx`. The run takes
about 40 seconds: first-run create uses the real scrypt cost, and the lock/unlock
test waits out the 5-second unlock rate limit like a user would.

The tests use only synthetic data (throwaway passwords, `example.com` / `example.org`
credentials, a generated fake PDF) in a temp vault directory that is deleted
afterwards. They touch no real drive, corpus, or network.

## AutomationId convention

- Format: `<Screen>.<Element>`, PascalCase, ending in the control kind:
  `Button`, `Box` (text input), `Text`, `List`, `Toggle`, `Combo`, `Card`.
- Screens: `Create`, `Unlock`, `Browse`, `Setup`, `Creds` (password manager
  list), `CredEdit` (credential editor).
- Ids are unique per window, except the per-card ids inside `Creds.List`
  (`Creds.SiteText`, `Creds.PasswordText`, `Creds.RevealToggle`, ...), which repeat
  on every credential card. Tests scope by the card.
- Set with `AutomationProperties.AutomationId="..."` in
  `src/EmergencyArchive.UI/MainWindow.axaml`.
- Ids are a test contract. Renaming one breaks these tests on purpose; update
  both together.
- New interactive control or status text? Give it an id in the same change.

Key ids: `Browse.StatusText` is the banner after unlocking or creating,
`Setup.StatusText` is the add-documents result, `Browse.DocumentList` is both the
document list and the search results, `Browse.ReadOnlyBadge` is the READ ONLY badge.

## Helpers

- `GuiDriver`: `Find`, `Click`, `Type`, `PressEnter`, `WaitUntil`, `UnlockThroughUi`.
  Waiting pumps the UI dispatcher so background work (indexing, imports) finishes.
- `TestData` / `GuiJourneyBase` (`TestVault.cs`): constants, the fake-PDF
  generator, and the per-test temp vault (selected through the
  `EMERGENCY_ARCHIVE_VAULT_PATH` override). All tests share the `gui` collection
  and run one at a time because that override is process-wide.
- `HeadlessAppBuilder`: the headless `AppBuilder` for the real `App`. Production
  startup (`Program.cs`) is not changed.

## Coverage boundary

Not drivable headless, covered by manual testing only. Each has a skipped test in
`NativeDialogCoverageTests` so the gap shows in every run:

- Add file(s), add folder, replace file pickers.
- Export document save dialog.
- Open document (launches an external program).
- KeePass (.kdbx) import and export pickers.
- The Windows SmartScreen prompt (an OS prompt outside the app; no test).

Where a flow starts at a native dialog, the tests call the same view-model hook the
click handler calls with the picked file (`SetupViewModel.AddFilesFromPaths`,
`CredentialViewModel.BeginImport` / `BeginExport`) and assert the rendered result.
The dialog itself is not exercised.

Skipped while the guide findings are open (they fail today by design of the bug):

- F5: the "archive created" banner names `RUN ESTATE-PLANNING SETUP`, which is not a
  button.
- F7: the static READ ONLY badge shows while the owner can add documents in SETUP.

Remove the `Skip` when the copy is fixed. The tests check the invariant (every
ALL-CAPS button name in the banner is a real button; the badge does not claim
READ ONLY), not exact wording.
