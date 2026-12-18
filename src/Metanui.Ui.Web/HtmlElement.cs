using Metanui.Reactive;
using Metanui.Ui.Web.Dom;

namespace Metanui.Ui.Web;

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
        var read = _textBinding;

        if (read is not null)
        {
            var textNode = Browser.Document.CreateTextNode("");

            element.InsertBefore(textNode, null);
            Bindings.Fused(() => textNode.Data = read());
        }
        else if (_text is not null)
        {
            element.InsertBefore(Browser.Document.CreateTextNode(_text), null);
        }

        var childContext = context.ForChild(element);

        foreach (var child in _children)
        {
            child.Mount(childContext);
        }

        FinishMount(context, element);
    }
}
