namespace Metanui.Ui;

/// <summary>Layout and visual properties collected on an <see cref="ElementWidget" /> before mount.</summary>
public sealed class ElementStyle
{
    public const int Unset = int.MinValue;

    public int PaddingTop { get; set; } = Unset;

    public int PaddingRight { get; set; } = Unset;

    public int PaddingBottom { get; set; } = Unset;

    public int PaddingLeft { get; set; } = Unset;

    public int MarginTop { get; set; } = Unset;

    public int MarginRight { get; set; } = Unset;

    public int MarginBottom { get; set; } = Unset;

    public int MarginLeft { get; set; } = Unset;

    public int Width { get; set; } = Unset;

    public int Height { get; set; } = Unset;

    public bool Fill { get; set; }

    public string? Background { get; set; }

    public string? Foreground { get; set; }

    public Alignment AlignItems { get; set; }

    public int GridRow { get; set; } = Unset;

    public int GridColumn { get; set; } = Unset;

    public int GridRowSpan { get; set; } = Unset;

    public int GridColumnSpan { get; set; } = Unset;
}
