namespace Metanui.Ui.Scenarios.Fakes;

/// <summary>
/// A fake platform element capturing properties, layout metadata, children, and interactive handlers.
/// </summary>
public sealed class FakeElement(string tag) : FakeNode
{
    private readonly List<FakeNode> _children = [];

    public string Tag => tag;

    public string Text { get; set; } = "";

    public int FontSize { get; set; }

    public bool Bold { get; set; }

    public bool Disabled { get; set; }

    public string Placeholder { get; set; } = "";

    public string Value { get; set; } = "";

    public bool Checked { get; set; }

    public bool Visible { get; set; } = true;

    public bool Vertical { get; set; }

    public string? Rows { get; set; }

    public string? Columns { get; set; }

    public int Spacing { get; set; }

    public int BorderWidth { get; set; }

    public string? BorderColor { get; set; }

    public int CornerRadius { get; set; }

    public ElementStyle? Style { get; set; }

    public Action? ClickHandler { get; set; }

    public Action<string>? InputHandler { get; set; }

    public Action<bool>? ChangedHandler { get; set; }

    /// <summary>Every child, anchors included.</summary>
    public int ChildCount => _children.Count;

    /// <summary>The child at <paramref name="index" />, anchors included.</summary>
    public FakeNode ChildAt(int index) => _children[index];

    public void Click()
    {
        var handler = ClickHandler;

        if (handler is not null)
        {
            handler();
        }
    }

    public void Type(string value)
    {
        Value = value;

        var handler = InputHandler;

        if (handler is not null)
        {
            handler(value);
        }
    }

    public void Toggle(bool isChecked)
    {
        Checked = isChecked;

        var handler = ChangedHandler;

        if (handler is not null)
        {
            handler(isChecked);
        }
    }

    public override string Print()
    {
        var visibility = Visible ? "" : "[hidden]";

        if (Tag == "label")
        {
            return $"label\"{Text}\"{visibility}";
        }

        if (Tag == "button")
        {
            var disabled = Disabled ? "[disabled]" : "";

            return $"button\"{Text}\"{disabled}{visibility}";
        }

        if (Tag == "input")
        {
            var disabled = Disabled ? "[disabled]" : "";

            return $"input\"{Value}\"{disabled}{visibility}";
        }

        if (Tag == "checkbox")
        {
            var state = Checked ? "[checked]" : "";

            return $"checkbox{state}{visibility}";
        }

        var text = Text.Length == 0 ? "" : $"\"{Text}\"";
        var children = PrintChildren();
        var content = children.Length == 0 ? "" : $"({children})";

        return $"{Tag}{text}{content}{visibility}";
    }

    /// <summary>The visible children separated by spaces.</summary>
    public string PrintChildren()
    {
        var printed = "";

        foreach (var child in _children)
        {
            var part = child.Print();

            if (part.Length == 0)
            {
                continue;
            }

            printed = printed.Length == 0 ? part : $"{printed} {part}";
        }

        return printed;
    }

    internal void InsertBefore(FakeNode node, FakeNode? anchor)
    {
        if (ReferenceEquals(node, anchor))
        {
            return;
        }

        node.Parent?.RemoveChild(node);

        var index = anchor is null ? _children.Count : IndexOf(anchor);

        _children.Insert(index, node);
        node.Parent = this;
    }

    internal void RemoveChild(FakeNode node)
    {
        _children.RemoveAt(IndexOf(node));
        node.Parent = null;
    }

    private int IndexOf(FakeNode node)
    {
        var index = _children.IndexOf(node);

        if (index < 0)
        {
            throw new InvalidOperationException($"The node is not a child of {Tag}.");
        }

        return index;
    }
}
