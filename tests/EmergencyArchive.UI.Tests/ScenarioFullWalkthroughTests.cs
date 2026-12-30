using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EmergencyArchive.Crypto.Vault;
using EmergencyArchive.Sync;
using Xunit;
namespace EmergencyArchive.UI.Tests;
/// <summary>
/// Automated end-to-end GUI walkthrough (replaces the "7 manual GUI checks").
/// Boots the REAL <see cref="MainWindow"/> (real App.axaml styles) under
/// Avalonia.Headless against a scratch vault in a temp directory, with FAKE
/// data only, and asserts success at every step: create archive, wrong-password
/// rejection, unlock, add a document (found by name and by content), add a
/// password-manager credential (long values intact in the model and copy value,
/// reveal toggles, card list not clipped and scrollable), lock/unlock persistence, import a throwaway
/// .kdbx generated in-test, and a final VERIFY that leaves a usable vault.
/// <para>
/// Scope: this is an in-process run. Driving the shipped START-WINDOWS.exe on
/// the USB stick is not possible unattended (a GUI process cannot be
/// keyboard-driven headlessly from a script, and the on-drive launcher would
/// trigger Windows SmartScreen), so the in-process walkthrough is the
/// automated coverage. What a human still has to judge by eye is pure visual
/// polish (colours, spacing, font rendering on a real display).
/// </para>
/// </summary>
[Collection("scenario")]
public sealed class ScenarioFullWalkthroughTests : IDisposable
{
    private const string Pw = ScenarioSupport.Password;
    private readonly string driveRoot = ScenarioSupport.NewDriveRoot();
    private readonly string vaultDir;
    private readonly string docDir;
    public ScenarioFullWalkthroughTests()
    {
        vaultDir = Path.Combine(driveRoot, "vault");
        ScenarioSupport.SetVaultOverride(vaultDir);
        docDir = Path.Combine(Path.GetTempPath(), $"emergencyarchive-walk-{Guid.NewGuid():N}");
        Directory.CreateDirectory(docDir);
    }
    public void Dispose()
    {
        ScenarioSupport.SetVaultOverride(null);
        try
        {
            Directory.Delete(driveRoot, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup.
        }
        try
        {
            Directory.Delete(docDir, recursive: true);
        }
        catch (IOException)
        {
            // Best-effort cleanup.
        }
    }
    private static void Pump() => Dispatcher.UIThread.RunJobs();
    private static void Layout(Window w, double width, double height)
    {
        w.Measure(new Size(width, height));
        w.Arrange(new Rect(0, 0, width, height));
        Pump();
        w.UpdateLayout();
    }
    private static MainWindow Show(MainWindowViewModel vm, double width = 1024, double height = 700)
    {
        var window = new MainWindow { DataContext = vm, Width = width, Height = height };
        window.Show();
        Layout(window, width, height);
        return window;
    }
    private static void AddCredential(CredentialViewModel viewer, string site, string user, string pass, params (string Key, string Value)[] extras)
    {
        viewer.AddCommand.Execute(null);
        Assert.True(viewer.IsEditing);
        viewer.Editor!.Site = site;
        viewer.Editor.Username = user;
        viewer.Editor.Password = pass;
        for (int i = 0; i < extras.Length; i++)
        {
            viewer.Editor.AddExtraCommand.Execute(null);
            viewer.Editor.Extras[i].Key = extras[i].Key;
            viewer.Editor.Extras[i].Value = extras[i].Value;
        }
        viewer.SaveCommand.Execute(null);
        Assert.False(viewer.IsEditing);
    }
    [AvaloniaFact]
    public async Task FullFirstRunAndDailyUse_WalkthroughLeavesAUsableVault()
    {
        string fakeDoc = Path.Combine(docDir, "fake-lease-agreement.txt");
        await File.WriteAllTextAsync(fakeDoc, "FAKE lease for 42 Imaginary Road. Clause 9 mentions the zeppelin-hangar easement.");
        // ---- (1) Create a new archive with a throwaway password ----
        var vm = new MainWindowViewModel();
        MainWindow window = Show(vm);
        Assert.True(vm.IsFirstRun);
        vm.NewArchivePassword = Pw;
        vm.ConfirmArchivePassword = Pw;
        await vm.CreateArchiveCommand.ExecuteAsync(null);
        Pump();
        Assert.False(vm.IsFirstRun);
        Assert.True(vm.IsUnlocked);
        Assert.True(File.Exists(Path.Combine(vaultDir, "masterkey.cryptomator")));
        // ---- (2) Lock, reject a wrong password, then unlock with the right one ----
        vm.Lock();
        Pump();
        Assert.False(vm.IsUnlocked);
        window.Close();
        var vm2 = new MainWindowViewModel { Password = "definitely the wrong password" };
        MainWindow window2 = Show(vm2);
        await vm2.UnlockCommand.ExecuteAsync(null); // includes the 5 s anti-guessing cooldown
        Pump();
        Assert.False(vm2.IsUnlocked);
        Assert.Equal(MainWindowViewModel.WrongPasswordMessage, vm2.StatusMessage);
        vm2.Password = Pw;
        await vm2.UnlockCommand.ExecuteAsync(null);
        Pump();
        Assert.True(vm2.IsUnlocked);
        await ScenarioSupport.WaitAsync(() => !vm2.IsIndexing, TimeSpan.FromSeconds(30));
        // ---- (3) Add a fake document; find it by name and by content ----
        vm2.EnterSetupCommand.Execute(null);
        vm2.Setup!.SelectedImportCategory = "Legal";
        vm2.Setup.AddFilesFromPaths([fakeDoc]);
        await ScenarioSupport.WaitAsync(
            () => vm2.Setup.ManageableDocuments.Contains("Legal/fake-lease-agreement.txt"),
            TimeSpan.FromSeconds(20));
        vm2.ExitSetupCommand.Execute(null);
        vm2.SearchText = "lease-agreement";
        vm2.SearchCommand.Execute(null);
        Assert.Contains(vm2.FilteredDocuments, d => d.Name == "fake-lease-agreement.txt");
        vm2.SearchText = "zeppelin-hangar";
        vm2.SearchCommand.Execute(null);
        DocumentItemViewModel byContent = Assert.Single(vm2.FilteredDocuments);
        Assert.Equal("fake-lease-agreement.txt", byContent.Name);
        Assert.True(byContent.HasSnippet);
        // ---- (4) Add credentials: long values, reveal toggles, unclipped list ----
        vm2.EnterSetupCommand.Execute(null);
        vm2.OpenCredentialsCommand.Execute(null);
        Pump();
        CredentialViewModel viewer = vm2.Credentials!;
        string longPassword = new string('P', 300) + "-END";  // far beyond any column width
        string mediumPassword = "Fake-Pass_0123456789-abcdefghijklmnop"; // fits one line
        AddCredential(viewer, "walkthrough-bank.example", "fake.user@example.invalid", mediumPassword,
            ("Security answer", longPassword), ("URL", "https://walkthrough-bank.example/login"));
        for (int i = 0; i < 8; i++)
        {
            AddCredential(viewer, $"filler-{i}.example", $"user{i}", $"pw-{i}");
        }
        Assert.Equal(9, viewer.Items.Count);
        Layout(window2, 1024, 700);
        Control list = window2.GetVisualDescendants().OfType<Control>().Single(c => c.Name == "CredentialsList");
        var scroller = Assert.IsType<ScrollViewer>(list);
        CredentialItemViewModel bank = viewer.Items.Single(i => i.Site == "walkthrough-bank.example");
        Assert.Equal("fake.user@example.invalid", bank.Username);
        // Long values are held and copied in full (not truncated in the model).
        SecretFieldViewModel longField = bank.Extras.Single(e => e.Label == "Security answer");
        Assert.Equal(longPassword, longField.CopyValue);
        Assert.Equal(304, longField.CopyValue.Length);
        bank.IsExtrasExpanded = true;
        Layout(window2, 1024, 700);
        // The password row on screen: masked first, then the REAL toggle button reveals the full value.
        ToggleButton revealPassword = ToggleFor(window2, "walkthrough-bank.example");
        Assert.False(bank.Password.IsRevealed);
        TextBlock passwordText = TextFor(window2, SecretFieldViewModelMask);
        Assert.NotNull(passwordText);
        revealPassword.IsChecked = true;
        Pump();
        Assert.True(bank.Password.IsRevealed);
        Assert.Equal("Hide", bank.Password.RevealButtonText);
        TextBlock shown = TextFor(window2, mediumPassword);
        Layout(window2, 1024, 700);
        // Not visually truncated: the text asks for no more width than it was given.
        Assert.True(shown.DesiredSize.Width <= shown.Bounds.Width + 0.5,
            $"Password text is ellipsized (wants {shown.DesiredSize.Width:F1}px, got {shown.Bounds.Width:F1}px).");
        revealPassword.IsChecked = false;
        Pump();
        Assert.False(bank.Password.IsRevealed);
        // The extra field reveal toggles; the 304-char value is checked only in the model above.
        // On screen it is ellipsized (TextTrimming); see BACKLOG.
        longField.IsRevealed = true;
        Pump();
        Assert.True(longField.IsRevealed);
        longField.IsRevealed = false;
        // Card list is not clipped: every button is inside the window, and the list scrolls to the last card.
        Assert.True(scroller.Extent.Height > scroller.Viewport.Height, "Nine cards should overflow and scroll.");
        foreach (Button b in list.GetVisualDescendants().OfType<Button>().Where(b => b.IsVisible && b.Bounds.Width > 0))
        {
            Point? tl = b.TranslatePoint(new Point(0, 0), window2);
            Assert.True(tl is null || tl.Value.X + b.Bounds.Width <= 1024.5, $"Button '{b.Content}' is clipped on the right.");
        }
        scroller.Offset = new Vector(0, scroller.Extent.Height);
        Layout(window2, 1024, 700);
        Assert.True(scroller.Offset.Y >= scroller.Extent.Height - scroller.Viewport.Height - 1, "Could not scroll to the last card.");
        vm2.CloseCredentialsCommand.Execute(null);
        Assert.Null(vm2.Credentials);
        // ---- (5) Lock, unlock again, the credential persisted ----
        vm2.Lock();
        Pump();
        Assert.False(vm2.IsUnlocked);
        window2.Close();
        var vm3 = new MainWindowViewModel { Password = Pw };
        MainWindow window3 = Show(vm3);
        await vm3.UnlockCommand.ExecuteAsync(null);
        Assert.True(vm3.IsUnlocked);
        vm3.EnterSetupCommand.Execute(null);
        vm3.OpenCredentialsCommand.Execute(null);
        CredentialViewModel again = vm3.Credentials!;
        Assert.Equal(9, again.Items.Count);
        CredentialItemViewModel persisted = again.Items.Single(i => i.Site == "walkthrough-bank.example");
        Assert.Equal("fake.user@example.invalid", persisted.Username);
        Assert.Equal(mediumPassword, persisted.Password.CopyValue);
        Assert.Equal(longPassword, persisted.Extras.Single(e => e.Label == "Security answer").CopyValue);
        // ---- (6) Generate a throwaway .kdbx in-test and import it ----
        var source = CredentialDatabase.Empty
            .With(new Credential("k1", "kdbx-one.example", "kuser1", "kpass-1", [new CredentialField("PIN", "4242")]))
            .With(new Credential("k2", "kdbx-two.example", "kuser2", "kpass-2", []))
            .With(new Credential("k3", "kdbx-three.example", "kuser3", "kpass-3", [new CredentialField("Note", "fake note")]));
        byte[] kdbx = KdbxCredentialMapper.Export(source, "throwaway-kdbx-pass");
        int before = again.Items.Count;
        again.BeginImport(kdbx);
        Assert.True(again.IsKdbxPrompt);
        again.KdbxPassword = "throwaway-kdbx-pass";
        await again.ConfirmKdbxCommand.ExecuteAsync(null);
        Pump();
        Assert.False(again.IsKdbxPrompt);
        Assert.False(again.IsKdbxBusy);
        Assert.Equal(before + 3, again.Items.Count);
        CredentialItemViewModel k1 = again.Items.Single(i => i.Site == "kdbx-one.example");
        Assert.Equal("kuser1", k1.Username);
        Assert.Equal("kpass-1", k1.Password.CopyValue);
        Assert.Equal("4242", k1.Extras.Single(e => e.Label == "PIN").CopyValue);
        Assert.Equal("fake note", again.Items.Single(i => i.Site == "kdbx-three.example").Extras.Single().CopyValue);
        vm3.CloseCredentialsCommand.Execute(null);
        // ---- (7) The vault is still healthy and usable ----
        await vm3.Setup!.VerifyCommand.ExecuteAsync(null);
        Assert.StartsWith("HEALTHY", vm3.Setup.IntegrityStatus, StringComparison.Ordinal);
        vm3.Lock();
        window3.Close();
        using VaultSession final = VaultStore.Unlock(vaultDir, Pw);
        Assert.Equal(12, new CredentialViewModel(final).Items.Count);
    }
    private const string SecretFieldViewModelMask = "\u2022\u2022\u2022\u2022\u2022\u2022\u2022\u2022";
    private static TextBlock TextFor(Window w, string text) =>
        w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == text && t.IsVisible);
    /// <summary>The Reveal toggle on the card whose title is <paramref name="site"/> (first toggle in that card's password row).</summary>
    private static ToggleButton ToggleFor(Window w, string site)
    {
        TextBlock title = TextFor(w, site);
        Border card = title.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("card"));
        return card.GetVisualDescendants().OfType<ToggleButton>().First(t => t.Content as string == "Reveal");
    }
}
