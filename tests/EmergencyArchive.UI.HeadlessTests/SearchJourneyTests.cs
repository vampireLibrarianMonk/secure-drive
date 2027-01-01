using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;
using static EmergencyArchive.UI.HeadlessTests.GuiDriver;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>Journey 3: search. The vault is seeded with two synthetic text documents before the window opens.</summary>
[Collection("gui")]
public sealed class SearchJourneyTests : GuiJourneyBase
{
    /// <summary>Seeds two synthetic documents through the UI hook, then locks so the test opens a fresh window.</summary>
    private void SeedVault()
    {
        CreateCheapVault();
        string incoming = Path.Combine(WorkDir, "incoming");
        Directory.CreateDirectory(incoming);
        string hit = Path.Combine(incoming, "zebra-policy.txt");
        string other = Path.Combine(incoming, "garden-notes.txt");
        File.WriteAllText(hit, $"Harborview fake policy {TestData.SearchTerm}");
        File.WriteAllText(other, "Unrelated notes about tomatoes and watering.");

        (MainWindow window, MainWindowViewModel vm) = ShowWindow();
        UnlockThroughUi(window, TestData.Password);
        Click(window, "Browse.SetupButton");
        WaitUntil(() => IsShown(window, "Setup.AddFilesButton"), "the Setup screen");
        vm.Setup!.AddFilesFromPaths([hit, other]);
        WaitForText(window, "Setup.StatusText", "Added 2 documents");
        window.Close();
        Pump();
    }
    private static string RenderedText(Control root) =>
        string.Join(" | ", root.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));

    private MainWindow OpenSearchReadyBrowse()
    {
        SeedVault();
        (MainWindow window, _) = ShowWindow();
        UnlockThroughUi(window, TestData.Password);
        WaitForText(window, "Browse.IndexStatusText", "Search ready");
        return window;
    }

    [AvaloniaFact]
    public void SearchingASeededTerm_ListsExactlyTheMatchingDocument()
    {
        MainWindow window = OpenSearchReadyBrowse();
        try
        {
            Assert.Equal(2, Find<ListBox>(window, "Browse.DocumentList").ItemCount);

            Type(window, "Browse.SearchBox", TestData.SearchTerm);
            PressEnter(window);
            WaitForText(window, "Browse.ResultsSummaryText", "content match");

            ListBox list = Find<ListBox>(window, "Browse.DocumentList");
            Assert.Equal(1, list.ItemCount);
            string rendered = RenderedText(list);
            Assert.Contains("zebra-policy.txt", rendered, StringComparison.Ordinal);
            Assert.DoesNotContain("garden-notes.txt", rendered, StringComparison.Ordinal);
            Assert.StartsWith("1 content match", TextOf(window, "Browse.ResultsSummaryText"), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void SearchingATermThatIsNotThere_ShowsNoResults()
    {
        MainWindow window = OpenSearchReadyBrowse();
        try
        {
            Type(window, "Browse.SearchBox", "quokka9999");
            PressEnter(window);
            WaitForText(window, "Browse.ResultsSummaryText", "content match");

            Assert.Equal(0, Find<ListBox>(window, "Browse.DocumentList").ItemCount);
            Assert.StartsWith("0 content match", TextOf(window, "Browse.ResultsSummaryText"), StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }
}
