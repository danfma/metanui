namespace Metanui.Ui.Scenarios.Fakes;

/// <summary>A fake container and renderer to mount a scenario's widget tree into.</summary>
public sealed class FakeHost
{
    public FakeWidgetRenderer Renderer { get; } = new();

    public FakeElement Container { get; } = new("root");

    public IDisposable Mount(Widget root) => WidgetApp.Mount(root, Container, Renderer);

    /// <summary>The container's visible children.</summary>
    public string Print() => Container.PrintChildren();
}
