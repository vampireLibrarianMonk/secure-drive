# Software Bill of Materials (plain-language summary)

`sbom/bom.json` is the authoritative, machine-readable list. This page is a human summary and can lag the JSON slightly.

## What this is and why it exists

A Software Bill of Materials (SBOM) is an ingredient list for software: every third-party library the project builds with, and its version. This app holds a family's most sensitive documents, so you should be able to see exactly what outside code is inside it. The SBOM is in the CycloneDX format and is committed to this repository.

`bom.json` lists 50 third-party packages (CycloneDX 1.7). It does not list the project's own code, the .NET runtime, or the operating system.

## What the app depends on

Package versions below are the ones in `bom.json`.

**Cryptography**
- `BouncyCastle.Cryptography` 2.7.0: the primitives for the Cryptomator format 8 vault (scrypt, AES key wrap, AES/CMAC) and for the project's own KeePass (KDBX) import/export code (Argon2id, AES-CBC, ChaCha20). It is the only third-party crypto library in the list.

**Search and document reading**
- `Microsoft.Data.Sqlite` 10.0.12 (with its `Microsoft.Data.Sqlite.Core` part): the local search index (SQLite with full-text search).
- `SQLitePCLRaw.*` (core, provider, bundle, and the `e_sqlite3` native library) 2.1.12: the SQLite engine that `Microsoft.Data.Sqlite` uses.
- `PdfPig` 0.1.16: pulls text out of PDFs so they can be searched.

**User interface**
- `Avalonia` 11.3.21 plus `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Fonts.Inter`, and `CommunityToolkit.Mvvm` 8.4.2: the cross-platform windowing toolkit, theme, font, and view-model helpers.
- Avalonia's own supporting packages: `Avalonia.Skia`, `Avalonia.Win32`, `Avalonia.X11`, `Avalonia.Native`, `Avalonia.FreeDesktop`, `Avalonia.Controls.ColorPicker`, `Avalonia.Themes.Simple`, `Avalonia.Remote.Protocol`, `Avalonia.BuildServices`, `Avalonia.Angle.Windows.Natives`, `MicroCom.Runtime`, `Tmds.DBus.Protocol`. These draw the window and talk to Windows, Linux, and macOS.
- Rendering: `SkiaSharp` 2.88.9 and `HarfBuzzSharp` 8.3.1.1, each with native-asset packages for Windows, Linux, macOS, and WebAssembly. These are native graphics and text-shaping code.

**Development and test only (not part of a Release build)**
- `Avalonia.Diagnostics` 11.3.21: a UI inspector. The UI project references it only in `Debug` builds, so it is absent from the `Release` configuration that releases are published from.
- `Avalonia.Headless` 11.3.21: used by the `tools/CaptureScreens` helper (and, through `Avalonia.Headless.XUnit`, the UI tests) to render the UI without a display.
- Test tooling: `xunit` and its parts (`xunit.core`, `xunit.assert`, `xunit.abstractions`, `xunit.analyzers`, `xunit.extensibility.core`, `xunit.extensibility.execution`, `xunit.runner.visualstudio`), `Avalonia.Headless.XUnit`, `Microsoft.NET.Test.Sdk`, `Microsoft.TestPlatform.ObjectModel`, `Microsoft.TestPlatform.TestHost`, and `Microsoft.CodeCoverage`.

KeePass (KDBX) import/export is implemented in the project's own code on top of BouncyCastle, so no separate KDBX package appears in the list.

## Direct vs. transitive, runtime vs. test-only

- **Direct** packages are the ones the project files name. `Directory.Packages.props` lists 14 of them: Avalonia, Avalonia.Desktop, Avalonia.Diagnostics, Avalonia.Fonts.Inter, Avalonia.Themes.Fluent, CommunityToolkit.Mvvm, BouncyCastle.Cryptography, Microsoft.Data.Sqlite, PdfPig, Microsoft.NET.Test.Sdk, xunit, xunit.runner.visualstudio, Avalonia.Headless.XUnit, and Avalonia.Headless.
- **Transitive** packages are everything else in `bom.json`. They are pulled in by the direct ones, and central pinning (`CentralPackageTransitivePinningEnabled`) fixes their versions too.
- **Runtime vs. test-only:** `bom.json` marks 13 packages with scope `excluded`. These are the xunit packages, the test SDK, test-platform and code-coverage packages, and `Avalonia.Headless.XUnit`. The other 37 are marked `required`. That label comes from how the SBOM tool scans every project, including test and tool projects. It does not mean all 37 ship. `Avalonia.Diagnostics` and `Avalonia.Headless` are marked `required` but are development-only, as described above. The split in this page comes from the project files, not from that label alone.
- Not determined here: which individual native-asset packages (for example the macOS or WebAssembly ones) end up in a given published build. That depends on the publish settings, so check the actual release contents if it matters to you.

## Verifying

- Open `sbom/bom.json` in any CycloneDX-compatible tool.
- Exact versions are pinned in [`Directory.Packages.props`](../Directory.Packages.props).
- Each release includes `SHA256SUMS.txt` and a Sigstore build-provenance attestation, both produced by [`release.yml`](../.github/workflows/release.yml). Check a download with `gh attestation verify <file> -R vampireLibrarianMonk/secure-drive` and compare its SHA-256 hash with `SHA256SUMS.txt`.

## How it stays current

`scripts/generate-sbom.ps1` regenerates `bom.json` from the pinned package versions. It is run for each release and the result is committed here. See [README.md](README.md) for the command.

