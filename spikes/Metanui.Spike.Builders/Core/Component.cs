namespace Metanui.Spike.Builders.Core;

/// <summary>A reusable component that composes child widgets once in <see cref="Build" /> with no wrapper element.</summary>
public abstract class Component : Widget
{
    public override void Mount(MountContext context) => Build().Mount(context);

    protected abstract Widget Build();
}
