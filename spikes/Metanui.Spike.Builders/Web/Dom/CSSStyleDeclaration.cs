using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Minimal external DOM <c>CSSStyleDeclaration</c> surface.</summary>
[External]
public interface CSSStyleDeclaration
{
    string GetPropertyValue(string property);

    void SetProperty(string property, string? value);

    string RemoveProperty(string property);
}
