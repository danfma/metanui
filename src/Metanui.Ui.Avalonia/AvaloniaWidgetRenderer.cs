using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using AvaloniaBorder = Avalonia.Controls.Border;
using AvaloniaButton = Avalonia.Controls.Button;
using AvaloniaCheckBox = Avalonia.Controls.CheckBox;
using AvaloniaGrid = Avalonia.Controls.Grid;

namespace Metanui.Ui.Avalonia;

/// <summary>
/// Avalonia implementation of <see cref="IWidgetRenderer" /> mapping builders onto native panels
/// and controls.
/// </summary>
public sealed class AvaloniaWidgetRenderer : IWidgetRenderer
{
    public static bool IsAnchor(object node) => node is RegionAnchor;

    public object CreateAnchor() => new RegionAnchor();

    public void Insert(object parent, object node, object? before)
    {
        var children = ResolveChildren(parent);
        var child = (Control)node;
        var anchor = (Control?)before;

        if (ReferenceEquals(child, anchor))
        {
            return;
        }

        if (child.Parent is Panel currentParent)
        {
            currentParent.Children.Remove(child);
        }

        var index = anchor is null ? children.Count : IndexOf(children, anchor);

        children.Insert(index, child);

        if (parent is StackContainer stackHost)
        {
            stackHost.ApplyCrossAlignment(child);
        }
    }

    public void Remove(object parent, object node)
    {
        var children = ResolveChildren(parent);
        var child = (Control)node;

        children.RemoveAt(IndexOf(children, child));
    }

    public object CreateStack(bool vertical, int spacing) => new StackContainer(vertical, spacing);

    public object CreateGrid(string? rows, string? columns, int spacing) =>
        new GridContainer(rows, columns, spacing);

    public object CreateBorder(int borderWidth, string? borderColor, int cornerRadius) =>
        new AvaloniaBorder
        {
            BorderThickness = new Thickness(borderWidth),
            BorderBrush = borderColor is not null ? Brush.Parse(borderColor) : null,
            CornerRadius = new CornerRadius(cornerRadius),
            Child = new Panel(),
        };

    public object CreateLabel(string text, int fontSize, bool bold)
    {
        var label = new TextBlock { Text = text };

        if (fontSize > 0)
        {
            label.FontSize = fontSize;
        }

        if (bold)
        {
            label.FontWeight = FontWeight.Bold;
        }

        return label;
    }

    public void SetLabelText(object node, string value) => ((TextBlock)node).Text = value;

    public object CreateButton(string text, bool disabled) =>
        new AvaloniaButton { Content = text, IsEnabled = !disabled };

    public void SetButtonText(object node, string value) => ((AvaloniaButton)node).Content = value;

    public void SetButtonDisabled(object node, bool disabled) =>
        ((AvaloniaButton)node).IsEnabled = !disabled;

    public void OnButtonClick(object node, Action handler) =>
        ((AvaloniaButton)node).Click += (_, _) => handler();

    public object CreateTextInput(string placeholder, string value, bool disabled) =>
        new ManagedTextBox
        {
            PlaceholderText = placeholder,
            Text = value,
            IsEnabled = !disabled,
        };

    public void SetTextInputValue(object node, string value) =>
        ((ManagedTextBox)node).SetValueSilently(value);

    public void SetTextInputDisabled(object node, bool disabled) =>
        ((TextBox)node).IsEnabled = !disabled;

    public void OnTextInput(object node, Action<string> handler) =>
        ((ManagedTextBox)node).ListenInput(handler);

    public object CreateCheckbox(string label, bool isChecked) =>
        new ManagedCheckBox { Content = label.Length > 0 ? label : null, IsChecked = isChecked };

    public void SetCheckboxChecked(object node, bool value) =>
        ((ManagedCheckBox)node).SetCheckedSilently(value);

    public void OnCheckboxChanged(object node, Action<bool> handler) =>
        ((ManagedCheckBox)node).ListenChanged(handler);

    public void ApplyLayout(object node, ElementStyle style)
    {
        var control = (Control)node;

        if (
            HasAnySide(style.PaddingTop, style.PaddingRight, style.PaddingBottom, style.PaddingLeft)
        )
        {
            ApplyPadding(
                control,
                ToThickness(
                    style.PaddingTop,
                    style.PaddingRight,
                    style.PaddingBottom,
                    style.PaddingLeft
                )
            );
        }

        if (HasAnySide(style.MarginTop, style.MarginRight, style.MarginBottom, style.MarginLeft))
        {
            control.Margin = ToThickness(
                style.MarginTop,
                style.MarginRight,
                style.MarginBottom,
                style.MarginLeft
            );
        }

        if (style.Width != ElementStyle.Unset)
        {
            control.Width = style.Width;
        }

        if (style.Height != ElementStyle.Unset)
        {
            control.Height = style.Height;
        }

        if (style.Fill)
        {
            control.HorizontalAlignment = HorizontalAlignment.Stretch;
            control.VerticalAlignment = VerticalAlignment.Stretch;
        }

        if (style.Background is not null)
        {
            ApplyBackground(control, Brush.Parse(style.Background));
        }

        if (style.Foreground is not null)
        {
            TextElement.SetForeground(control, Brush.Parse(style.Foreground));
        }

        if (style.AlignItems != Alignment.Default && control is StackContainer stackHost)
        {
            stackHost.SetCrossAlignment(style.AlignItems);
        }

        if (style.GridRow != ElementStyle.Unset)
        {
            AvaloniaGrid.SetRow(control, style.GridRow);
        }

        if (style.GridColumn != ElementStyle.Unset)
        {
            AvaloniaGrid.SetColumn(control, style.GridColumn);
        }

        if (style.GridRowSpan > 1)
        {
            AvaloniaGrid.SetRowSpan(control, style.GridRowSpan);
        }

        if (style.GridColumnSpan > 1)
        {
            AvaloniaGrid.SetColumnSpan(control, style.GridColumnSpan);
        }
    }

    public void SetVisible(object node, bool visible) => ((Control)node).IsVisible = visible;

    private static Controls ResolveChildren(object parent) =>
        parent switch
        {
            StackContainer stack => stack.Panel.Children,
            GridContainer grid => grid.Grid.Children,
            AvaloniaBorder border when border.Child is Panel inner => inner.Children,
            Panel panel => panel.Children,
            _ => throw new InvalidOperationException(
                $"Unsupported Avalonia container type: {parent.GetType().FullName}."
            ),
        };

    private static int IndexOf(Controls children, Control target)
    {
        var index = children.IndexOf(target);

        if (index < 0)
        {
            throw new InvalidOperationException("The reference control is not a child of parent.");
        }

        return index;
    }

    private static bool HasAnySide(int top, int right, int bottom, int left) =>
        top != ElementStyle.Unset
        || right != ElementStyle.Unset
        || bottom != ElementStyle.Unset
        || left != ElementStyle.Unset;

    private static Thickness ToThickness(int top, int right, int bottom, int left) =>
        new(
            left != ElementStyle.Unset ? left : 0,
            top != ElementStyle.Unset ? top : 0,
            right != ElementStyle.Unset ? right : 0,
            bottom != ElementStyle.Unset ? bottom : 0
        );

    private static void ApplyPadding(Control control, Thickness padding)
    {
        if (control is AvaloniaBorder border)
        {
            border.Padding = padding;

            return;
        }

        if (control is TextBlock textBlock)
        {
            textBlock.Padding = padding;

            return;
        }

        if (control is TemplatedControl templated)
        {
            templated.Padding = padding;
        }
    }

    private static void ApplyBackground(Control control, IBrush brush)
    {
        if (control is AvaloniaBorder border)
        {
            border.Background = brush;

            return;
        }

        if (control is Panel panel)
        {
            panel.Background = brush;

            return;
        }

        if (control is TemplatedControl templated)
        {
            templated.Background = brush;

            return;
        }

        if (control is TextBlock textBlock)
        {
            textBlock.Background = brush;
        }
    }
}
