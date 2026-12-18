using Avalonia;
using Avalonia.Headless;
using Avalonia.Themes.Fluent;

namespace Metanui.Ui.Avalonia.Tests;

internal sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApp>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
