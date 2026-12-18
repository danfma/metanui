using Metano.Annotations;
using Metanui.Reactive;

namespace Metanui.Ui;

/// <summary>Shared layout, visibility, and grid-placement modifiers for <see cref="ElementWidget" />s.</summary>
[NoContainer]
public static class WidgetModifiers
{
    public static T Padding<T>(this T widget, int all)
        where T : ElementWidget
    {
        var style = widget.EnsureStyle();

        style.PaddingTop = all;
        style.PaddingRight = all;
        style.PaddingBottom = all;
        style.PaddingLeft = all;

        return widget;
    }

    public static T Padding<T>(this T widget, int vertical, int horizontal)
        where T : ElementWidget
    {
        var style = widget.EnsureStyle();

        style.PaddingTop = vertical;
        style.PaddingBottom = vertical;
        style.PaddingRight = horizontal;
        style.PaddingLeft = horizontal;

        return widget;
    }

    public static T Margin<T>(this T widget, int all)
        where T : ElementWidget
    {
        var style = widget.EnsureStyle();

        style.MarginTop = all;
        style.MarginRight = all;
        style.MarginBottom = all;
        style.MarginLeft = all;

        return widget;
    }

    public static T Margin<T>(this T widget, int vertical, int horizontal)
        where T : ElementWidget
    {
        var style = widget.EnsureStyle();

        style.MarginTop = vertical;
        style.MarginBottom = vertical;
        style.MarginRight = horizontal;
        style.MarginLeft = horizontal;

        return widget;
    }

    public static T Width<T>(this T widget, int width)
        where T : ElementWidget
    {
        widget.EnsureStyle().Width = width;

        return widget;
    }

    public static T Height<T>(this T widget, int height)
        where T : ElementWidget
    {
        widget.EnsureStyle().Height = height;

        return widget;
    }

    public static T Fill<T>(this T widget, bool fill = true)
        where T : ElementWidget
    {
        widget.EnsureStyle().Fill = fill;

        return widget;
    }

    public static T Background<T>(this T widget, string color)
        where T : ElementWidget
    {
        widget.EnsureStyle().Background = color;

        return widget;
    }

    public static T Foreground<T>(this T widget, string color)
        where T : ElementWidget
    {
        widget.EnsureStyle().Foreground = color;

        return widget;
    }

    public static T Visible<T>(this T widget, bool visible)
        where T : ElementWidget
    {
        widget.SetInitialVisible(visible);

        return widget;
    }

    public static T BindVisible<T>(this T widget, IReadable<bool> source)
        where T : ElementWidget
    {
        widget.SetVisibleBinding(() => source.Value);

        return widget;
    }

    public static T BindVisible<T>(this T widget, Func<bool> read)
        where T : ElementWidget
    {
        widget.SetVisibleBinding(read);

        return widget;
    }

    public static T Row<T>(this T widget, int row)
        where T : ElementWidget
    {
        widget.EnsureStyle().GridRow = row;

        return widget;
    }

    public static T Column<T>(this T widget, int column)
        where T : ElementWidget
    {
        widget.EnsureStyle().GridColumn = column;

        return widget;
    }

    public static T RowSpan<T>(this T widget, int span)
        where T : ElementWidget
    {
        widget.EnsureStyle().GridRowSpan = span;

        return widget;
    }

    public static T ColumnSpan<T>(this T widget, int span)
        where T : ElementWidget
    {
        widget.EnsureStyle().GridColumnSpan = span;

        return widget;
    }

    public static T AlignStart<T>(this T widget)
        where T : ElementWidget
    {
        widget.EnsureStyle().AlignItems = Alignment.Start;

        return widget;
    }

    public static T AlignCenter<T>(this T widget)
        where T : ElementWidget
    {
        widget.EnsureStyle().AlignItems = Alignment.Center;

        return widget;
    }

    public static T AlignEnd<T>(this T widget)
        where T : ElementWidget
    {
        widget.EnsureStyle().AlignItems = Alignment.End;

        return widget;
    }

    public static T AlignStretch<T>(this T widget)
        where T : ElementWidget
    {
        widget.EnsureStyle().AlignItems = Alignment.Stretch;

        return widget;
    }
}
