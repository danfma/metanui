using Avalonia.Controls;

namespace Metanui.Ui.Avalonia;

/// <summary>Avalonia-specific escape hatches exposed as fluent extensions on <see cref="ElementWidget" />s.</summary>
public static class AvaloniaWidgetExtensions
{
    public static T Control<T>(this T widget, Action<Control> configure)
        where T : ElementWidget
    {
        widget.AddMountHook(native => configure((Control)native));

        return widget;
    }

    public static T Classes<T>(this T widget, params string[] classNames)
        where T : ElementWidget
    {
        widget.AddMountHook(native =>
        {
            var classes = ((Control)native).Classes;

            foreach (var className in classNames)
            {
                if (!string.IsNullOrEmpty(className))
                {
                    classes.Add(className);
                }
            }
        });

        return widget;
    }
}
