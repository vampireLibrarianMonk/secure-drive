using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Xunit;
using static EmergencyArchive.UI.HeadlessTests.GuiDriver;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// Journey 1: first run. No vault on the drive, so the CREATE YOUR ARCHIVE screen
/// is shown; the owner types a password twice and clicks CREATE ARCHIVE. Uses the
/// real scrypt cost (the view model offers no hook), so creation takes seconds.
/// </summary>
[Collection("gui")]
public sealed class FirstRunJourneyTests : GuiJourneyBase
{
    private const string F5Skip =
        "F5 open on master: the create-success banner names 'RUN ESTATE-PLANNING SETUP', which is not a button. " +
        "Un-skip when the banner copy is fixed.";

    private const string F7Skip =
        "F7 open on master: the static READ ONLY badge is shown while the owner can add documents in SETUP. " +
        "Un-skip when the badge is fixed.";

    private static readonly Regex CapsPhrase = new(@"\b[A-Z][A-Z\-]+(?: [A-Z\-]+)*\b", RegexOptions.Compiled);

    private void CreateThroughUi(MainWindow window, string password, string confirm)
    {
        Assert.True(IsShown(window, "Create.PasswordBox"), "CREATE YOUR ARCHIVE screen should show on first run.");
        Assert.False(IsShown(window, "Unlock.PasswordBox"), "The unlock screen must not show on first run.");
        Type(window, "Create.PasswordBox", password);
        Type(window, "Create.ConfirmBox", confirm);
        Click(window, "Create.CreateButton");
    }

    [AvaloniaFact]
    public void CreateArchive_AdvancesToTheUnlockedArchive_WithTheCreatedBanner()
    {
        (MainWindow window, MainWindowViewModel vm) = ShowWindow();
        try
        {
            CreateThroughUi(window, TestData.Password, TestData.Password);
            WaitUntil(() => IsShown(window, "Browse.SearchBox"), "the Browse screen after creating the archive", 90);

            Assert.False(IsShown(window, "Create.PasswordBox"));
            Assert.False(IsShown(window, "Unlock.PasswordBox"));
            Assert.Contains("Archive created and unlocked.", TextOf(window, "Browse.StatusText"), StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(VaultDir, "masterkey.cryptomator")), "The vault should exist in the temp vault directory.");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CreateArchive_WithMismatchedPasswords_ShowsTheMessageAndStaysOnTheCreateScreen()
    {
        (MainWindow window, _) = ShowWindow();
        try
        {
            CreateThroughUi(window, TestData.Password, TestData.WrongPassword);

            Assert.Contains("do not match", TextOf(window, "Create.StatusText"), StringComparison.Ordinal);
            Assert.True(IsShown(window, "Create.PasswordBox"));
            Assert.False(IsShown(window, "Browse.SearchBox"));
            Assert.False(File.Exists(Path.Combine(VaultDir, "masterkey.cryptomator")));
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>F5: every ALL-CAPS button name the banner tells the user to click must be a real button.</summary>
    [AvaloniaFact(Skip = F5Skip)]
    public void CreatedBanner_OnlyNamesButtonsThatExist()
    {
        (MainWindow window, _) = ShowWindow();
        try
        {
            CreateThroughUi(window, TestData.Password, TestData.Password);
            WaitUntil(() => IsShown(window, "Browse.SearchBox"), "the Browse screen after creating the archive", 90);

            string banner = TextOf(window, "Browse.StatusText");
            Click(window, "Browse.SetupButton");
            WaitUntil(() => IsShown(window, "Setup.AddFilesButton"), "the Setup screen");
            string[] buttonLabels = window.GetVisualDescendants()
                .OfType<Button>()
                .Select(b => b.Content as string)
                .Where(s => !string.IsNullOrEmpty(s))
                .Select(s => s!)
                .ToArray();

            string[] unknown = CapsPhrase.Matches(banner)
                .Select(m => m.Value)
                .Where(name => !buttonLabels.Any(label => label.Contains(name, StringComparison.Ordinal)))
                .ToArray();

            Assert.True(unknown.Length == 0, $"The banner names buttons that do not exist: {string.Join(", ", unknown)}. Banner: {banner}");
        }
        finally
        {
            window.Close();
        }
    }

    /// <summary>F7: the badge must not call the archive READ ONLY while the owner can add documents.</summary>
    [AvaloniaFact(Skip = F7Skip)]
    public void ReadOnlyBadge_IsNotShown_WhileTheOwnerCanAddDocuments()
    {
        (MainWindow window, _) = ShowWindow();
        try
        {
            CreateThroughUi(window, TestData.Password, TestData.Password);
            WaitUntil(() => IsShown(window, "Browse.SearchBox"), "the Browse screen after creating the archive", 90);

            Click(window, "Browse.SetupButton");
            WaitUntil(() => IsShown(window, "Setup.AddFilesButton"), "the Setup screen");
            Assert.True(Find<Button>(window, "Setup.AddFilesButton").IsEffectivelyEnabled, "The owner should be able to add files.");
            Click(window, "Setup.DoneButton");
            WaitUntil(() => IsShown(window, "Browse.SearchBox"), "the Browse screen");

            bool badgeClaimsReadOnly = IsShown(window, "Browse.ReadOnlyBadge")
                && TextOf(window, "Browse.ReadOnlyBadge").Contains("READ ONLY", StringComparison.OrdinalIgnoreCase);
            Assert.False(badgeClaimsReadOnly, "Browse.ReadOnlyBadge says READ ONLY although SETUP lets the owner add documents.");
        }
        finally
        {
            window.Close();
        }
    }
}
