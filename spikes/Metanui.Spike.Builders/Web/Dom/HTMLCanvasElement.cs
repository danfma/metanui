using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Minimal external DOM <c>HTMLCanvasElement</c> surface.</summary>
[External]
public interface HTMLCanvasElement : HTMLElement
{
    int Width { get; set; }

    int Height { get; set; }
}
