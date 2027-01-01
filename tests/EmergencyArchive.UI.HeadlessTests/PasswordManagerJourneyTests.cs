using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input.Platform;
using Xunit;
using static EmergencyArchive.UI.HeadlessTests.GuiDriver;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>Journey 5: the password manager, with one faux credential (example.com / example.org / SAMPLE).</summary>
[Collection("gui")]
public sealed class PasswordManagerJourneyTests : GuiJourneyBase
{
    private const string Bullet = "\u2022";

    private (MainWindow Window, MainWindowViewModel Vm) OpenPasswordManager()
    {
        CreateCheapVault();
        (MainWindow window, MainWindowViewModel vm) = ShowWindow();
        UnlockThroughUi(window, TestData.Password);
        Click(window, "Browse.SetupButton");
        WaitUntil(() => IsShown(window, "Setup.OpenCredsButton"), "the Setup screen");
        Click(window, "Setup.OpenCredsButton");
        WaitUntil(() => IsShown(window, "Creds.AddButton"), "the password manager");
        return (window, vm);
    }

    private static void AddFauxCredential(MainWindow window)
    {
        Click(window, "Creds.AddButton");
        WaitUntil(() => IsShown(window, "CredEdit.SiteBox"), "the credential editor");
        Type(window, "CredEdit.SiteBox", TestData.FauxSite);
        Type(window, "CredEdit.UsernameBox", TestData.FauxUser);
        Type(window, "CredEdit.PasswordBox", TestData.FauxSecret);
        Click(window, "CredEdit.SaveButton");
        WaitUntil(() => IsShown(window, "Creds.SiteText"), "the saved credential card");
    }

    [AvaloniaFact]
    public void AddedCredential_AppearsWithThePasswordMasked_AndRevealTogglesIt()
    {
        (MainWindow window, _) = OpenPasswordManager();
        try
        {
            AddFauxCredential(window);

            Assert.Equal(TestData.FauxSite, TextOf(window, "Creds.SiteText"));
            Assert.Equal(TestData.FauxUser, TextOf(window, "Creds.UsernameText"));
            string masked = TextOf(window, "Creds.PasswordText");
            Assert.DoesNotContain(TestData.FauxSecret, masked, StringComparison.Ordinal);
            Assert.Contains(Bullet, masked, StringComparison.Ordinal);
            ToggleButton reveal = Find<ToggleButton>(window, "Creds.RevealToggle");
            Assert.Equal("Reveal", reveal.Content);

            Click(window, reveal);
            Assert.Equal(TestData.FauxSecret, TextOf(window, "Creds.PasswordText"));
            Assert.Equal("Hide", reveal.Content);

            Click(window, reveal);
            Assert.Equal(masked, TextOf(window, "Creds.PasswordText"));
            Assert.Equal("Reveal", reveal.Content);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CopyButtons_PutTheValuesOnTheClipboard_AndReportIt()
    {
        (MainWindow window, _) = OpenPasswordManager();
        try
        {
            AddFauxCredential(window);
            IClipboard clipboard = window.Clipboard ?? throw new InvalidOperationException("The headless platform exposes no clipboard.");

            Click(window, "Creds.CopyUsernameButton");
            WaitUntil(() => TextOf(window, "Browse.StatusText").StartsWith("Copied 'Username'", StringComparison.Ordinal), "the username copy message");
            Assert.Equal(TestData.FauxUser, ReadClipboard(clipboard));

            Click(window, "Creds.CopyPasswordButton");
            WaitUntil(() => TextOf(window, "Browse.StatusText").StartsWith("Copied 'Password'", StringComparison.Ordinal), "the password copy message");
            Assert.Contains("cleared automatically in 30 seconds", TextOf(window, "Browse.StatusText"), StringComparison.Ordinal);
            Assert.Equal(TestData.FauxSecret, ReadClipboard(clipboard));
        }
        finally
        {
            window.Close();
        }
    }

    private static string? ReadClipboard(IClipboard clipboard)
    {
        Task<string?> read = clipboard.TryGetTextAsync();
        WaitUntil(() => read.IsCompleted, "the clipboard read", 10);
        return read.Result;
    }
    [AvaloniaFact]
    public void KdbxPrompts_AppearForImportAndExport_AndCanBeCancelled()
    {
        (MainWindow window, MainWindowViewModel vm) = OpenPasswordManager();
        try
        {
            Assert.False(IsShown(window, "Creds.KdbxPasswordBox"));

            // The IMPORT/EXPORT buttons open native pickers; these are the hooks their handlers call next.
            vm.Credentials!.BeginExport(_ => Task.CompletedTask);
            WaitUntil(() => IsShown(window, "Creds.KdbxPasswordBox"), "the export password prompt");
            Click(window, "Creds.KdbxCancelButton");
            WaitUntil(() => !IsShown(window, "Creds.KdbxPasswordBox"), "the prompt to close");

            vm.Credentials.BeginImport([1, 2, 3]);
            WaitUntil(() => IsShown(window, "Creds.KdbxPasswordBox"), "the import password prompt");
            Click(window, "Creds.KdbxCancelButton");
            WaitUntil(() => !IsShown(window, "Creds.KdbxPasswordBox"), "the prompt to close");
        }
        finally
        {
            window.Close();
        }
    }
}
