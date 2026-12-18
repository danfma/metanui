namespace Metanui.Ui;

/// <summary>
/// A widget backed by a single native element, supporting shared layout/visibility modifiers and
/// platform-specific mount hooks (such as Web escape hatches).
/// </summary>
public abstract class ElementWidget : Widget
{
    private ElementStyle? _style;
    private Action<object>? _mountHook;
    private InitialVisibility _initialVisibility;
    private Func<bool>? _visibleBinding;

    public void AddMountHook(Action<object> hook)
    {
        var previous = _mountHook;

        _mountHook = previous is null
            ? hook
            : native =>
            {
                previous(native);
                hook(native);
            };
    }

    internal ElementStyle EnsureStyle() => _style ??= new ElementStyle();

    internal void SetInitialVisible(bool visible)
    {
        _initialVisibility = visible ? InitialVisibility.Visible : InitialVisibility.Hidden;
        _visibleBinding = null;
    }

    internal void SetVisibleBinding(Func<bool> read) => _visibleBinding = read;

    protected void FinishMount(MountContext context, object nativeElement)
    {
        if (_style is not null)
        {
            context.Renderer.ApplyLayout(nativeElement, _style);
        }

        var read = _visibleBinding;

        if (read is not null)
        {
            Bindings.Fused(() => context.Renderer.SetVisible(nativeElement, read()));
        }
        else if (_initialVisibility != InitialVisibility.Default)
        {
            context.Renderer.SetVisible(
                nativeElement,
                _initialVisibility == InitialVisibility.Visible
            );
        }

        var mountHook = _mountHook;

        if (mountHook is not null)
        {
            mountHook(nativeElement);
        }

        context.Insert(nativeElement);
    }
}
