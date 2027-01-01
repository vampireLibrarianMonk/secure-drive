using Avalonia;
using Avalonia.Headless;
using EmergencyArchive.UI;
using EmergencyArchive.UI.HeadlessTests;

// Headless host wired to the REAL application (App.axaml: FluentTheme + AppStyles),
// so MainWindow renders as at runtime. Program.cs (UsePlatformDetect) is untouched;
// this builder exists only in the test assembly.
[assembly: AvaloniaTestApplication(typeof(HeadlessAppBuilder))]

namespace EmergencyArchive.UI.HeadlessTests;

public static class HeadlessAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
