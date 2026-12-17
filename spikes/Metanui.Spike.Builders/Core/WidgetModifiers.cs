using Metano.Annotations;
using Metanui.Reactive;

namespace Metanui.Spike.Builders.Core;

/// <summary>Shared layout, visibility, and grid-placement modifiers for <see cref="ElementWidget" />s.</summary>
[NoContainer]
public static class WidgetModifiers
{
    public static T Padding<T>(this T widget, int all)
        where T : ElementWidget
    {
        widget.Style.PaddingTop = all;
        widget.Style.PaddingRight = all;
        widget.Style.PaddingBottom = all;
        widget.Style.PaddingLeft = all;

        return widget;
    }

    public static T Padding<T>(this T widget, int vertical, int horizontal)
        where T : ElementWidget
    {
        widget.Style.PaddingTop = vertical;
        widget.Style.PaddingBottom = vertical;
        widget.Style.PaddingRight = horizontal;
        widget.Style.PaddingLeft = horizontal;

        return widget;
    }

    public static T Margin<T>(this T widget, int all)
        where T : ElementWidget
    {
        widget.Style.MarginTop = all;
        widget.Style.MarginRight = all;
        widget.Style.MarginBottom = all;
        widget.Style.MarginLeft = all;

        return widget;
    }

    public static T Margin<T>(this T widget, int vertical, int horizontal)
        where T : ElementWidget
    {
        widget.Style.MarginTop = vertical;
        widget.Style.MarginBottom = vertical;
        widget.Style.MarginRight = horizontal;
        widget.Style.MarginLeft = horizontal;

        return widget;
    }

    public static T Width<T>(this T widget, int width)
        where T : ElementWidget
    {
        widget.Style.Width = width;

        return widget;
    }

    public static T Height<T>(this T widget, int height)
        where T : ElementWidget
    {
        widget.Style.Height = height;

        return widget;
    }

    public static T Fill<T>(this T widget, bool fill = true)
        where T : ElementWidget
    {
        widget.Style.Fill = fill;

        return widget;
    }

    public static T Background<T>(this T widget, string color)
        where T : ElementWidget
    {
        widget.Style.Background = color;

        return widget;
    }

    public static T Foreground<T>(this T widget, string color)
        where T : ElementWidget
    {
        widget.Style.Foreground = color;

        return widget;
    }

    public static T Visible<T>(this T widget, bool visible)
        where T : ElementWidget
    {
        widget.InitialVisible = visible;
        widget.VisibleBinding = null;

        return widget;
    }

    public static T BindVisible<T>(this T widget, IReadable<bool> source)
        where T : ElementWidget
    {
        widget.VisibleBinding = () => source.Value;

        return widget;
    }

    public static T BindVisible<T>(this T widget, Func<bool> read)
        where T : ElementWidget
    {
        widget.VisibleBinding = read;

        return widget;
    }

    public static T Row<T>(this T widget, int row)
        where T : ElementWidget
    {
        widget.Style.GridRow = row;

        return widget;
    }

    public static T Column<T>(this T widget, int column)
        where T : ElementWidget
    {
        widget.Style.GridColumn = column;

        return widget;
    }

    public static T RowSpan<T>(this T widget, int span)
        where T : ElementWidget
    {
        widget.Style.GridRowSpan = span;

        return widget;
    }

    public static T ColumnSpan<T>(this T widget, int span)
        where T : ElementWidget
    {
        widget.Style.GridColumnSpan = span;

        return widget;
    }

    public static T AlignStart<T>(this T widget)
        where T : ElementWidget
    {
        widget.Style.AlignItems = Alignment.Start;

        return widget;
    }

    public static T AlignCenter<T>(this T widget)
        where T : ElementWidget
    {
        widget.Style.AlignItems = Alignment.Center;

        return widget;
    }

    public static T AlignEnd<T>(this T widget)
        where T : ElementWidget
    {
        widget.Style.AlignItems = Alignment.End;

        return widget;
    }

    public static T AlignStretch<T>(this T widget)
        where T : ElementWidget
    {
        widget.Style.AlignItems = Alignment.Stretch;

        return widget;
    }
}
