using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;
using static EmergencyArchive.UI.HeadlessTests.GuiDriver;

namespace EmergencyArchive.UI.HeadlessTests;

/// <summary>
/// Journey 4: lock and unlock. Every password entry is rate limited (5 seconds
/// between attempts), so the test waits out the window like a real user would.
/// </summary>
[Collection("gui")]
public sealed class LockUnlockJourneyTests : GuiJourneyBase
{
    private static readonly TimeSpan RateWindow = TimeSpan.FromSeconds(5.5);

    private static void WaitOutRateLimit(DateTime lastAttempt) =>
        WaitUntil(() => DateTime.UtcNow - lastAttempt > RateWindow, "the unlock rate-limit window to pass", 15);

    [AvaloniaFact]
    public void WrongPassword_IsRefused_ThenRightPasswordUnlocks_LockClearsTheBox_AndUnlocksAgain()
    {
        CreateCheapVault();
        (MainWindow window, _) = ShowWindow();
        try
        {
            // Wrong password: the message shows and the lock screen stays.
            Type(window, "Unlock.PasswordBox", TestData.WrongPassword);
            DateTime wrongAt = DateTime.UtcNow;
            Click(window, "Unlock.UnlockButton");
            WaitForText(window, "Unlock.StatusText", "Unable to unlock archive.");
            Assert.True(IsShown(window, "Unlock.PasswordBox"));
            Assert.False(IsShown(window, "Browse.SearchBox"));

            // Right password after the rate-limit window.
            WaitOutRateLimit(wrongAt);
            Assert.Equal(string.Empty, Find<TextBox>(window, "Unlock.PasswordBox").Text ?? string.Empty);
            DateTime rightAt = DateTime.UtcNow;
            UnlockThroughUi(window, TestData.Password);
            Assert.False(IsShown(window, "Unlock.PasswordBox"));

            // LOCK returns to the lock screen with an empty password box.
            Click(window, "Browse.LockButton");
            WaitUntil(() => IsShown(window, "Unlock.PasswordBox"), "the lock screen after LOCK");
            Assert.False(IsShown(window, "Browse.SearchBox"));
            Assert.Equal(string.Empty, Find<TextBox>(window, "Unlock.PasswordBox").Text ?? string.Empty);

            // Unlock again.
            WaitOutRateLimit(rightAt);
            UnlockThroughUi(window, TestData.Password);
            Assert.True(IsShown(window, "Browse.LockButton"));
        }
        finally
        {
            window.Close();
        }
    }
}
