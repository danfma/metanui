using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Minimal external DOM <c>HTMLInputElement</c> surface.</summary>
[External]
public interface HTMLInputElement : HTMLElement
{
    string Type { get; set; }

    string Placeholder { get; set; }

    string Value { get; set; }

    bool Checked { get; set; }

    bool Disabled { get; set; }
}
