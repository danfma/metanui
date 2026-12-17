using Metano.Annotations;
using Metano.Interop;
using Metanui.Spike.Builders.Web.Dom;

namespace Metanui.Spike.Builders.Web;

/// <summary>Factory helpers for raw or typed HTML elements inside widget trees.</summary>
[NoContainer]
public static class Html
{
    public static HtmlElement Element(string tagName, Action<HTMLElement>? configure = null)
    {
        var element = new HtmlElement(tagName);

        if (configure is not null)
        {
            element.Configure(configure);
        }

        return element;
    }

    public static HtmlElement Element<TElement>(string tagName, Action<TElement> configure)
        where TElement : class, HTMLElement =>
        new HtmlElement(tagName).Configure(native => configure(native.UnsafeCast<TElement>()));
}
