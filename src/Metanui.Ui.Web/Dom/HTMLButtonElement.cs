using Metano.Annotations.TypeScript;

namespace Metanui.Ui.Web.Dom;

/// <summary>Minimal external DOM <c>HTMLButtonElement</c> surface.</summary>
[External]
public interface HTMLButtonElement : HTMLElement
{
    bool Disabled { get; set; }
}
