using Avalonia;
using Avalonia.Headless;

// Registers the headless Avalonia application for the entire test assembly.
// Replace TestApplication with the real App class once CalorieTracker.UI is added (step 8).
[assembly: AvaloniaTestApplication(typeof(CalorieTracker.E2E.Tests.TestApplication))]

namespace CalorieTracker.E2E.Tests;

/// <summary>
/// Minimal Avalonia app used for headless E2E tests.
/// Swap this out for the real App from CalorieTracker.UI in step 8.
/// </summary>
public class TestApplication : Avalonia.Application
{
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<TestApplication>()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}