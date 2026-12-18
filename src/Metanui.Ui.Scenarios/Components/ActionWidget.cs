namespace Metanui.Ui.Scenarios.Components;

/// <summary>Custom scenario widget executing an imperative action during mount.</summary>
internal sealed class ActionWidget(Action<MountContext> onMount) : Widget
{
    public override void Mount(MountContext context) => onMount(context);
}
