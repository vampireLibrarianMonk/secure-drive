using Xunit;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// Markers for interactions that open an OS-native dialog or launch another
/// program. Avalonia.Headless has no native shell, so these are covered by
/// manual testing only (see README.md). Each skip keeps the gap visible in every test run.
/// </summary>
public sealed class NativeDialogCoverageTests
{
    [Fact(Skip = "Native OS dialog: ADD FILE(S) file picker (Setup.AddFilesButton); covered by manual testing only (see README). The picked-paths hook is tested in AddDocumentJourneyTests.")]
    public void AddFilesPicker() { }

    [Fact(Skip = "Native OS dialog: ADD FOLDER picker (Setup.AddFolderButton); covered by manual testing only (see README).")]
    public void AddFolderPicker() { }

    [Fact(Skip = "Native OS dialog: REPLACE FILE picker (Setup.ReplaceButton); covered by manual testing only (see README).")]
    public void ReplaceFilePicker() { }

    [Fact(Skip = "Native OS dialog: EXPORT / COPY save dialog (Browse.ExportButton); covered by manual testing only (see README).")]
    public void ExportDocumentDialog() { }

    [Fact(Skip = "Native OS dialog: OPEN launches the document in the default external program (Browse.OpenButton, Process.Start); covered by manual testing only (see README).")]
    public void OpenDocumentInExternalProgram() { }

    [Fact(Skip = "Native OS dialog: KeePass IMPORT file picker (Creds.ImportButton); covered by manual testing only (see README). The password prompt hook is tested in PasswordManagerJourneyTests.")]
    public void KdbxImportPicker() { }

    [Fact(Skip = "Native OS dialog: KeePass EXPORT save dialog (Creds.ExportButton); covered by manual testing only (see README). The password prompt hook is tested in PasswordManagerJourneyTests.")]
    public void KdbxExportPicker() { }
}
