using Metanui.Reactive;
using Metanui.Spike.Builders.Core;
using Metanui.Spike.Builders.Web.Dom;

namespace Metanui.Spike.Builders.Web;

/// <summary>Raw HTML element escape hatch that participates cleanly in widget layouts and regions.</summary>
public sealed class HtmlElement(string tagName) : ElementWidget
{
    private string? _text;
    private Func<string>? _textBinding;
    private Widget[] _children = [];

    public HtmlElement Configure(Action<HTMLElement> configure)
    {
        AddMountHook(native => configure((HTMLElement)native));

        return this;
    }

    public HtmlElement Text(string text)
    {
        _text = text;
        _textBinding = null;

        return this;
    }

    public HtmlElement BindText(IReadable<string> source)
    {
        _textBinding = () => source.Value;

        return this;
    }

    public HtmlElement BindText(Func<string> read)
    {
        _textBinding = read;

        return this;
    }

    public HtmlElement Children(params Widget[] children)
    {
        _children = children;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = Browser.Document.CreateElement(tagName);

        if (_textBinding is not null)
        {
            var read = _textBinding;

            Bindings.Fused(() => element.TextContent = read());
        }
        else if (_text is not null)
        {
            element.TextContent = _text;
        }

        var childContext = context.ForChild(element);

        foreach (var child in _children)
        {
            child.Mount(childContext);
        }

        FinishMount(context, element);
    }
}
