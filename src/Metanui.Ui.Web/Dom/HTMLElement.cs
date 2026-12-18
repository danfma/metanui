using Metano.Annotations.TypeScript;

namespace Metanui.Ui.Web.Dom;

/// <summary>Minimal external DOM <c>HTMLElement</c> surface.</summary>
[External]
public interface HTMLElement : Node
{
    string TextContent { get; set; }

    string ClassName { get; set; }

    CSSStyleDeclaration Style { get; }

    void SetAttribute(string name, string value);

    void RemoveAttribute(string name);

    string? GetAttribute(string name);

    void AddEventListener(string type, Action listener);
}
