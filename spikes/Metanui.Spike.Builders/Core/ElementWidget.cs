namespace Metanui.Spike.Builders.Core;

/// <summary>
/// A widget backed by a single native element, supporting shared layout/visibility modifiers and
/// platform-specific mount hooks (such as Web escape hatches).
/// </summary>
public abstract class ElementWidget : Widget
{
    private List<Action<object>>? _mountHooks;

    internal ElementStyle Style { get; } = new();

    internal bool? InitialVisible { get; set; }

    internal Func<bool>? VisibleBinding { get; set; }

    public void AddMountHook(Action<object> hook)
    {
        _mountHooks ??= [];
        _mountHooks.Add(hook);
    }

    protected void FinishMount(MountContext context, object nativeElement)
    {
        context.Renderer.ApplyLayout(nativeElement, Style);

        if (VisibleBinding is not null)
        {
            var read = VisibleBinding;

            Bindings.Fused(() => context.Renderer.SetVisible(nativeElement, read()));
        }
        else if (InitialVisible is not null)
        {
            context.Renderer.SetVisible(nativeElement, InitialVisible.Value);
        }

        if (_mountHooks is not null)
        {
            foreach (var hook in _mountHooks)
            {
                hook(nativeElement);
            }
        }

        context.Insert(nativeElement);
    }
}
