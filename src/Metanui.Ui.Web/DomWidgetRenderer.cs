using Metanui.Ui.Web.Dom;

namespace Metanui.Ui.Web;

/// <summary>DOM implementation of <see cref="IWidgetRenderer" /> mapping builders to HTML and CSS Flexbox/Grid.</summary>
public sealed class DomWidgetRenderer : IWidgetRenderer
{
    private const string SavedDisplayAttribute = "data-metanui-display";

    public object CreateAnchor() => Browser.Document.CreateComment("");

    public void Insert(object parent, object node, object? before) =>
        ((Node)parent).InsertBefore((Node)node, (Node?)before);

    public void Remove(object parent, object node) => ((Node)parent).RemoveChild((Node)node);

    public object CreateStack(bool vertical, int spacing)
    {
        var element = Browser.Document.CreateElement("div");

        element.Style.SetProperty("display", "flex");
        element.Style.SetProperty("flex-direction", vertical ? "column" : "row");

        if (spacing > 0)
        {
            element.Style.SetProperty("gap", $"{spacing}px");
        }

        return element;
    }

    public object CreateGrid(string? rows, string? columns, int spacing)
    {
        var element = Browser.Document.CreateElement("div");

        element.Style.SetProperty("display", "grid");

        if (rows is not null)
        {
            element.Style.SetProperty("grid-template-rows", ToCssTracks(rows));
        }

        if (columns is not null)
        {
            element.Style.SetProperty("grid-template-columns", ToCssTracks(columns));
        }

        if (spacing > 0)
        {
            element.Style.SetProperty("gap", $"{spacing}px");
        }

        return element;
    }

    public object CreateBorder(int borderWidth, string? borderColor, int cornerRadius)
    {
        var element = Browser.Document.CreateElement("div");

        if (borderWidth > 0 || borderColor is not null)
        {
            element.Style.SetProperty("border-style", "solid");
        }

        if (borderWidth > 0)
        {
            element.Style.SetProperty("border-width", $"{borderWidth}px");
        }

        if (borderColor is not null)
        {
            element.Style.SetProperty("border-color", borderColor);
        }

        if (cornerRadius > 0)
        {
            element.Style.SetProperty("border-radius", $"{cornerRadius}px");
        }

        return element;
    }

    public object CreateLabel(string text, int fontSize, bool bold)
    {
        var element = Browser.Document.CreateElement("span");

        element.InsertBefore(Browser.Document.CreateTextNode(text), null);

        if (fontSize > 0)
        {
            element.Style.SetProperty("font-size", $"{fontSize}px");
        }

        if (bold)
        {
            element.Style.SetProperty("font-weight", "bold");
        }

        return element;
    }

    public void SetLabelText(object node, string value) => SetElementText((HTMLElement)node, value);

    public object CreateButton(string text, bool disabled)
    {
        var button = (HTMLButtonElement)Browser.Document.CreateElement("button");

        button.InsertBefore(Browser.Document.CreateTextNode(text), null);
        button.Disabled = disabled;

        return button;
    }

    public void SetButtonText(object node, string value) =>
        SetElementText((HTMLElement)node, value);

    public void SetButtonDisabled(object node, bool disabled) =>
        ((HTMLButtonElement)node).Disabled = disabled;

    public void OnButtonClick(object node, Action handler) =>
        ((HTMLElement)node).AddEventListener("click", handler);

    public object CreateTextInput(string placeholder, string value, bool disabled)
    {
        var input = (HTMLInputElement)Browser.Document.CreateElement("input");

        input.Type = "text";
        input.Placeholder = placeholder;
        input.Value = value;
        input.Disabled = disabled;

        return input;
    }

    public void SetTextInputValue(object node, string value)
    {
        var input = (HTMLInputElement)node;

        if (input.Value != value)
        {
            input.Value = value;
        }
    }

    public void SetTextInputDisabled(object node, bool disabled) =>
        ((HTMLInputElement)node).Disabled = disabled;

    public void OnTextInput(object node, Action<string> handler)
    {
        var input = (HTMLInputElement)node;

        input.AddEventListener("input", () => handler(input.Value));
    }

    public object CreateCheckbox(string label, bool isChecked)
    {
        var input = (HTMLInputElement)Browser.Document.CreateElement("input");

        input.Type = "checkbox";
        input.Checked = isChecked;

        if (label.Length > 0)
        {
            input.SetAttribute("aria-label", label);
        }

        return input;
    }

    public void SetCheckboxChecked(object node, bool value)
    {
        var input = (HTMLInputElement)node;

        if (input.Checked != value)
        {
            input.Checked = value;
        }
    }

    public void OnCheckboxChanged(object node, Action<bool> handler)
    {
        var input = (HTMLInputElement)node;

        input.AddEventListener("change", () => handler(input.Checked));
    }

    public void ApplyLayout(object node, ElementStyle style)
    {
        var css = ((HTMLElement)node).Style;

        ApplyBoxSpacing(
            css,
            "padding",
            style.PaddingTop,
            style.PaddingRight,
            style.PaddingBottom,
            style.PaddingLeft
        );

        ApplyBoxSpacing(
            css,
            "margin",
            style.MarginTop,
            style.MarginRight,
            style.MarginBottom,
            style.MarginLeft
        );

        if (style.Width != ElementStyle.Unset)
        {
            css.SetProperty("width", $"{style.Width}px");
        }

        if (style.Height != ElementStyle.Unset)
        {
            css.SetProperty("height", $"{style.Height}px");
        }

        if (style.Fill)
        {
            css.SetProperty("flex", "1");
        }

        if (style.Background is not null)
        {
            css.SetProperty("background", style.Background);
        }

        if (style.Foreground is not null)
        {
            css.SetProperty("color", style.Foreground);
        }

        var align = ToCssAlignItems(style.AlignItems);

        if (align is not null)
        {
            css.SetProperty("align-items", align);
        }

        ApplyGridAxis(css, "grid-row", style.GridRow, style.GridRowSpan);
        ApplyGridAxis(css, "grid-column", style.GridColumn, style.GridColumnSpan);
    }

    public void SetVisible(object node, bool visible)
    {
        var element = (HTMLElement)node;
        var current = element.Style.GetPropertyValue("display");

        if (!visible)
        {
            if (current.Length > 0 && current != "none")
            {
                element.SetAttribute(SavedDisplayAttribute, current);
            }

            element.Style.SetProperty("display", "none");

            return;
        }

        if (current != "none")
        {
            return;
        }

        var saved = element.GetAttribute(SavedDisplayAttribute);

        if (saved is not null)
        {
            element.Style.SetProperty("display", saved);
            element.RemoveAttribute(SavedDisplayAttribute);
        }
        else
        {
            element.Style.RemoveProperty("display");
        }
    }

    private static void SetElementText(HTMLElement element, string value)
    {
        var firstChild = element.FirstChild;

        if (firstChild is not null)
        {
            ((Text)firstChild).Data = value;

            return;
        }

        element.TextContent = value;
    }

    private static void ApplyBoxSpacing(
        CSSStyleDeclaration css,
        string property,
        int top,
        int right,
        int bottom,
        int left
    )
    {
        if (
            top != ElementStyle.Unset
            && right != ElementStyle.Unset
            && bottom != ElementStyle.Unset
            && left != ElementStyle.Unset
            && top == bottom
            && right == left
        )
        {
            css.SetProperty(property, top == right ? $"{top}px" : $"{top}px {right}px");

            return;
        }

        if (top != ElementStyle.Unset)
        {
            css.SetProperty($"{property}-top", $"{top}px");
        }

        if (right != ElementStyle.Unset)
        {
            css.SetProperty($"{property}-right", $"{right}px");
        }

        if (bottom != ElementStyle.Unset)
        {
            css.SetProperty($"{property}-bottom", $"{bottom}px");
        }

        if (left != ElementStyle.Unset)
        {
            css.SetProperty($"{property}-left", $"{left}px");
        }
    }

    private static void ApplyGridAxis(CSSStyleDeclaration css, string property, int index, int span)
    {
        if (index != ElementStyle.Unset)
        {
            var track = index + 1;

            css.SetProperty(property, span > 1 ? $"{track} / span {span}" : $"{track}");
        }
        else if (span > 1)
        {
            css.SetProperty(property, $"span {span}");
        }
    }

    private static string? ToCssAlignItems(Alignment alignment) =>
        alignment switch
        {
            Alignment.Start => "flex-start",
            Alignment.Center => "center",
            Alignment.End => "flex-end",
            Alignment.Stretch => "stretch",
            _ => null,
        };

    private static string ToCssTracks(string spec)
    {
        var parts = spec.Split(',');
        var joined = "";

        foreach (var part in parts)
        {
            var trimmed = part.Trim();

            if (trimmed.Length == 0)
            {
                continue;
            }

            var css = NormalizeTrack(trimmed);

            joined = joined.Length == 0 ? css : $"{joined} {css}";
        }

        return joined;
    }

    private static string NormalizeTrack(string token)
    {
        if (token == "Auto" || token == "auto")
        {
            return "auto";
        }

        if (token == "*")
        {
            return "1fr";
        }

        if (token.EndsWith("*"))
        {
            return $"{token.Substring(0, token.Length - 1)}fr";
        }

        if (IsAllDigits(token))
        {
            return $"{token}px";
        }

        return token;
    }

    private static bool IsAllDigits(string value)
    {
        if (value.Length == 0)
        {
            return false;
        }

        foreach (var ch in value)
        {
            if (ch < '0' || ch > '9')
            {
                return false;
            }
        }

        return true;
    }
}
