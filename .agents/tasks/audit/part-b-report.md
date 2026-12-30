# Part B report: wipe and reinstall D: (commit 55c9d25)

## What was on the drive before
D: label EMERGENCY, exFAT, removable, ORICO U3S-I (30.96 GB). It held a live vault (12 encrypted entries: masterkey.cryptomator, vault.cryptomator, 3 shard dirs, 2 dir.c9r markers, entries of 1782 B and 98 B), an old README.txt with "Placeholder ... Phase 1 build" text, an older START-WINDOWS.exe (54,004,128 B), old Linux .pdb files, and a layout-scaffolded marker dated 2026-11-14. The vault was never opened. No backup was made (the user declined).

## What was done
1. The user confirmed "yes" naming D:. My own wipe command was refused by the IDE permission layer, so I did not run it and did not look for a workaround. The user wiped D: themselves. I confirmed D:\ held only `System Volume Information`.
2. `scripts\publish.ps1` (Release, self-contained win-x64 and linux-x64) ran from the clean tree at 55c9d25.
3. `scripts\setup-drive.ps1 -DriveLetter D -SkipVault` ran, exit 0. No UAC or elevation was needed.

## Verified (I ran each of these)
- **Layout on D:** `app\windows`, `app\linux-x64`, `app\resources`, `public\`, an empty `vault\`, `README.txt`, `.emergency-archive-drive.json`, `START-WINDOWS.exe`, `START-LINUX`.
- **Hashes match the fresh build:**
  - `START-WINDOWS.exe` equals `app\windows\START-WINDOWS.exe` equals the published UI exe (ED8D6DF1...E892D).
  - `VaultCli.exe` matches the published one (FA4191A6...550E).
  - The Linux UI binary matches the published one (2C5B817D...F7BA).
  - `USER-GUIDE.md` equals `docs\USER-GUIDE.md`.
- **No "Phase" or "Placeholder" text** in `README.txt` or `public\RECOVERY-INSTRUCTIONS.txt`. I read both. They are generic and accurate, but they describe a `vault\` that does not exist until the user creates one.
- **`START-LINUX`:** it references `app/linux-x64` and has LF line endings.
- **Marker JSON:** it parses. `status` is `layout-scaffolded`, `archiveId` is null, and the created date is 2026-12-30.
- **VaultCli on a scratch vault in %TEMP%, not on D:**
  - `create` (two password lines on stdin), `put`, `list`, `get` and the round-trip content all worked.
  - A wrong password gave "Unable to unlock archive. The password was wrong." with exit 2.
  - `verify` right after a CLI `put` reported OVERALL: ISSUES FOUND with "Unexpected: 1". The CLI does not write the index entry the app writes, so this is probably expected. I did not confirm that `update` then `verify` fixes it, because that output was lost. The scratch vault is deleted.
- **Password entries and KDBX import, by existing tests only:**
  - Sync.Tests, filtered to Credential and Kdbx: 13 passed.
  - UI.Tests, filtered to Credential: 23 passed.
  - Crypto.Tests, filtered to Kdbx: 39 passed.
  - These cover the credential store and KDBX mapping and parsing. They are not a run of the GUI on the real drive.

## Findings
- `setup-drive.ps1` creates an empty `D:\vault` even with `-SkipVault`. The part-b procedure said "no vault\ by design".
- The Linux folder ships six `.pdb` files (about 190 KB). They are harmless clutter, and the old drive had them too.
- `VaultCli create --password-stdin` needs the password twice, on two lines. With one line it crashes in `ReadKey` (unhandled InvalidOperationException) instead of reporting an error. See `tools\VaultCli\Program.cs`, `PromptPassword`.
- I did not run the GUI. Vault creation, first unlock, adding a document, adding a password entry and KDBX import through the UI were not exercised on D:, because the GUI cannot be driven from here.

## The user must verify by hand
1. Double-click `D:\START-WINDOWS.exe`. Expect CREATE YOUR ARCHIVE. Enter a password, repeat it, and press Enter. Check that the progress indicator shows and that Enter works the same as Continue.
2. Click SETUP, edit the family letter, and click SAVE LETTER.
3. Add a document and confirm it appears in search. Lock, then unlock with the password. Confirm a wrong password is refused.
4. Add a password-manager entry. Check that long values are not truncated and that the credential list scrolls. Then lock and unlock and confirm the entry is still there.
5. Import a `.kdbx` file (a throwaway KDBX with 2 or 3 entries is best). Check the entry count and the field values, and that the progress indicator shows.
6. Run `VaultCli verify D:\vault` after these steps. It should report no issues.
7. Compare `D:\README.txt` and `public\RECOVERY-INSTRUCTIONS.txt` with what the app actually does. Both refer to `vault\` and the Setup Mode export.
