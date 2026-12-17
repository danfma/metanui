namespace Metanui.Spike.Builders.Core;

/// <summary>Layout and visual properties collected on an <see cref="ElementWidget" /> before mount.</summary>
public sealed class ElementStyle
{
    public int? PaddingTop { get; set; }

    public int? PaddingRight { get; set; }

    public int? PaddingBottom { get; set; }

    public int? PaddingLeft { get; set; }

    public int? MarginTop { get; set; }

    public int? MarginRight { get; set; }

    public int? MarginBottom { get; set; }

    public int? MarginLeft { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public bool Fill { get; set; }

    public string? Background { get; set; }

    public string? Foreground { get; set; }

    public Alignment AlignItems { get; set; }

    public int? GridRow { get; set; }

    public int? GridColumn { get; set; }

    public int? GridRowSpan { get; set; }

    public int? GridColumnSpan { get; set; }
}
