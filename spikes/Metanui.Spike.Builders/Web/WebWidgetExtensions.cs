using Metano.Annotations;
using Metanui.Spike.Builders.Core;
using Metanui.Spike.Builders.Web.Dom;

namespace Metanui.Spike.Builders.Web;

/// <summary>Web-specific HTML escape hatches exposed as fluent extensions on element widgets.</summary>
[NoContainer]
public static class WebWidgetExtensions
{
    public static T Html<T>(this T widget, Action<HTMLElement> configure)
        where T : ElementWidget
    {
        widget.AddMountHook(native => configure((HTMLElement)native));

        return widget;
    }

    public static TextInput HtmlInput(this TextInput widget, Action<HTMLInputElement> configure)
    {
        widget.AddMountHook(native => configure((HTMLInputElement)native));

        return widget;
    }

    public static T Class<T>(this T widget, string className)
        where T : ElementWidget
    {
        widget.AddMountHook(native => AppendClass((HTMLElement)native, className));

        return widget;
    }

    public static T BindClass<T>(this T widget, Func<string> read)
        where T : ElementWidget
    {
        widget.AddMountHook(native =>
        {
            var element = (HTMLElement)native;

            Bindings.Fused(() => element.ClassName = read());
        });

        return widget;
    }

    public static T Attr<T>(this T widget, string name, string? value)
        where T : ElementWidget
    {
        widget.AddMountHook(native => ApplyAttribute((HTMLElement)native, name, value));

        return widget;
    }

    public static T BindAttr<T>(this T widget, string name, Func<string?> read)
        where T : ElementWidget
    {
        widget.AddMountHook(native =>
        {
            var element = (HTMLElement)native;

            Bindings.Fused(() => ApplyAttribute(element, name, read()));
        });

        return widget;
    }

    public static T Style<T>(this T widget, string property, string? value)
        where T : ElementWidget
    {
        widget.AddMountHook(native => ApplyStyle((HTMLElement)native, property, value));

        return widget;
    }

    public static T BindStyle<T>(this T widget, string property, Func<string?> read)
        where T : ElementWidget
    {
        widget.AddMountHook(native =>
        {
            var element = (HTMLElement)native;

            Bindings.Fused(() => ApplyStyle(element, property, read()));
        });

        return widget;
    }

    public static T On<T>(this T widget, string eventName, Action handler)
        where T : ElementWidget
    {
        widget.AddMountHook(native => ((HTMLElement)native).AddEventListener(eventName, handler));

        return widget;
    }

    private static void AppendClass(HTMLElement element, string className)
    {
        if (className.Length == 0)
        {
            return;
        }

        element.ClassName =
            element.ClassName.Length == 0 ? className : $"{element.ClassName} {className}";
    }

    private static void ApplyAttribute(HTMLElement element, string name, string? value)
    {
        if (value is null)
        {
            element.RemoveAttribute(name);

            return;
        }

        element.SetAttribute(name, value);
    }

    private static void ApplyStyle(HTMLElement element, string property, string? value)
    {
        if (value is null)
        {
            element.Style.RemoveProperty(property);

            return;
        }

        element.Style.SetProperty(property, value);
    }
}
