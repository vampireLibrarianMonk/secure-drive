using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;
using static EmergencyArchive.UI.HeadlessTests.GuiDriver;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// Journey 2: add documents in SETUP. The native file picker cannot be driven
/// headless, so the test calls the same view-model hook the ADD FILE(S) click
/// handler calls with the picked paths; everything after that is asserted on the
/// rendered controls.
/// </summary>
[Collection("gui")]
public sealed class AddDocumentJourneyTests : GuiJourneyBase
{
    private (MainWindow Window, MainWindowViewModel Vm) OpenSetup()
    {
        CreateCheapVault();
        (MainWindow window, MainWindowViewModel vm) = ShowWindow();
        UnlockThroughUi(window, TestData.Password);
        Click(window, "Browse.SetupButton");
        WaitUntil(() => IsShown(window, "Setup.AddFilesButton"), "the add-documents card in SETUP");
        Assert.True(Find<Button>(window, "Setup.AddFilesButton").IsEffectivelyEnabled);
        return (window, vm);
    }

    private static string RenderedText(Control root) =>
        string.Join(" | ", root.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));

    [AvaloniaFact]
    public void AddingAFakePdf_ShowsTheSuccessMessage_AndTheDocumentAppearsInBrowse()
    {
        (MainWindow window, MainWindowViewModel vm) = OpenSetup();
        try
        {
            string pdf = TestData.WriteFakePdf(Path.Combine(WorkDir, "incoming"));

            vm.Setup!.AddFilesFromPaths([pdf]);
            WaitForText(window, "Setup.StatusText", "It is searchable now.");

            Assert.Contains("Added 1 document to 'Other'.", TextOf(window, "Setup.StatusText"), StringComparison.Ordinal);
            Click(window, "Setup.DoneButton");
            WaitUntil(() => IsShown(window, "Browse.DocumentList"), "the Browse screen");
            ListBox list = Find<ListBox>(window, "Browse.DocumentList");
            Assert.Equal(1, list.ItemCount);
            Assert.Contains("fake-policy.pdf", RenderedText(list), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AMissingFile_IsReportedByName_WithAReason()
    {
        (MainWindow window, MainWindowViewModel vm) = OpenSetup();
        try
        {
            string ghost = Path.Combine(WorkDir, "incoming", "ghost-scan.pdf");

            vm.Setup!.AddFilesFromPaths([ghost]);
            WaitForText(window, "Setup.StatusText", "No documents were added.");

            Assert.Contains(
                "ghost-scan.pdf (file not found; it may have been moved or deleted)",
                TextOf(window, "Setup.StatusText"),
                StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AnUnreadableFile_IsReportedByName_WithAReason_WhileTheGoodOneIsAdded()
    {
        (MainWindow window, MainWindowViewModel vm) = OpenSetup();
        try
        {
            string good = TestData.WriteFakePdf(Path.Combine(WorkDir, "incoming"), "good-policy.pdf");
            string locked = TestData.WriteFakePdf(Path.Combine(WorkDir, "incoming"), "locked-policy.pdf");

            // An exclusive handle makes the file unreadable for the import.
            using var hold = new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None);
            vm.Setup!.AddFilesFromPaths([good, locked]);
            WaitForText(window, "Setup.StatusText", "It is searchable now.");

            string status = TextOf(window, "Setup.StatusText");
            Assert.Contains("Added 1 document to 'Other'.", status, StringComparison.Ordinal);
            Assert.Contains(
                "locked-policy.pdf (could not be read; it may be open in another program or protected)",
                status,
                StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }
}
