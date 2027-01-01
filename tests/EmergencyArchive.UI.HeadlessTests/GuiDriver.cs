using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// Drives the real <see cref="MainWindow"/> like a user: controls are located by
/// <c>AutomationProperties.AutomationId</c>, clicked with real pointer events and
/// typed into with real key/text input. All waiting is synchronous polling that
/// pumps the UI dispatcher, so async view-model work can complete.
/// </summary>
public static class GuiDriver
{
    public static (MainWindow Window, MainWindowViewModel Vm) ShowWindow()
    {
        var vm = new MainWindowViewModel();
        var window = new MainWindow { DataContext = vm, Width = 1280, Height = 2400 };
        window.Show();
        Pump();
        return (window, vm);
    }

    public static void Pump()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    public static IReadOnlyList<T> FindAll<T>(Visual root, string automationId) where T : Control =>
        root.GetVisualDescendants()
            .OfType<T>()
            .Where(c => AutomationProperties.GetAutomationId(c) == automationId)
            .ToList();

    /// <summary>Finds exactly one control with the id; fails naming the id otherwise.</summary>
    public static T Find<T>(Visual root, string automationId) where T : Control
    {
        IReadOnlyList<T> matches = FindAll<T>(root, automationId);
        Assert.True(matches.Count == 1, $"Expected exactly one {typeof(T).Name} with AutomationId '{automationId}', found {matches.Count}.");
        return matches[0];
    }

    public static bool IsShown(Visual root, string automationId) =>
        FindAll<Control>(root, automationId) is [{ IsEffectivelyVisible: true }];

    public static string TextOf(Visual root, string automationId) =>
        Find<TextBlock>(root, automationId).Text ?? string.Empty;

    public static void Click(Window window, string automationId) =>
        Click(window, Find<Control>(window, automationId));

    public static void Click(Window window, Control control)
    {
        Pump();
        control.BringIntoView();
        Pump();
        string? id = AutomationProperties.GetAutomationId(control);
        Assert.True(control.IsEffectivelyVisible, $"'{id}' is not visible.");
        // Some buttons stay disabled while background work (e.g. indexing) finishes; wait like a user would.
        WaitUntil(() => control.IsEffectivelyEnabled, $"'{id}' to become enabled", 20);
        Point? centre = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
        Assert.True(centre.HasValue, $"'{id}' has no position in the window.");
        window.MouseMove(centre.Value);
        window.MouseDown(centre.Value, MouseButton.Left);
        window.MouseUp(centre.Value, MouseButton.Left);
        Pump();
    }

    /// <summary>Clicks the box to focus it, then types real text input.</summary>
    public static void Type(Window window, string automationId, string text)
    {
        TextBox box = Find<TextBox>(window, automationId);
        Click(window, box);
        Assert.True(box.IsFocused, $"'{automationId}' did not take focus when clicked.");
        window.KeyTextInput(text);
        Pump();
    }

    public static void PressEnter(Window window)
    {
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Pump();
    }

    public static void WaitUntil(Func<bool> condition, string what, int timeoutSeconds = 30)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        Pump();
        while (!condition() && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(25);
            Pump();
        }

        Assert.True(condition(), $"Timed out after {timeoutSeconds}s waiting for: {what}");
    }

    public static void WaitForText(Window window, string automationId, string expectedSubstring, int timeoutSeconds = 30) =>
        WaitUntil(
            () => TextOf(window, automationId).Contains(expectedSubstring, StringComparison.Ordinal),
            $"'{automationId}' to contain \"{expectedSubstring}\" (was \"{TextOf(window, automationId)}\")",
            timeoutSeconds);

    /// <summary>Types the password into the lock screen and clicks UNLOCK.</summary>
    public static void UnlockThroughUi(Window window, string password)
    {
        Type(window, "Unlock.PasswordBox", password);
        Click(window, "Unlock.UnlockButton");
        WaitUntil(() => IsShown(window, "Browse.SearchBox"), "the Browse screen after unlocking");
    }

    /// <summary>Text of every row's TextBlock with the id (per-row ids, e.g. the document list).</summary>
    public static IReadOnlyList<string> RowTexts(Visual root, string automationId) =>
        FindAll<TextBlock>(root, automationId).Select(t => t.Text ?? string.Empty).ToList();
}
