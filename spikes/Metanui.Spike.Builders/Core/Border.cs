namespace Metanui.Spike.Builders.Core;

/// <summary>Frames a single child widget with an optional border and corner radius.</summary>
public sealed class Border : ElementWidget
{
    private Widget? _child;
    private int _borderWidth;
    private string? _borderColor;
    private int _cornerRadius;

    public Border Child(Widget child)
    {
        _child = child;

        return this;
    }

    public Border BorderWidth(int width)
    {
        _borderWidth = width;

        return this;
    }

    public Border BorderColor(string color)
    {
        _borderColor = color;

        return this;
    }

    public Border CornerRadius(int radius)
    {
        _cornerRadius = radius;

        return this;
    }

    public override void Mount(MountContext context)
    {
        var element = context.Renderer.CreateBorder(_borderWidth, _borderColor, _cornerRadius);

        if (_child is not null)
        {
            _child.Mount(context.ForChild(element));
        }

        FinishMount(context, element);
    }
}
