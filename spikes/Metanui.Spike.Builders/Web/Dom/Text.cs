using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Minimal external DOM <c>Text</c> node surface.</summary>
[External]
public interface Text : Node
{
    string Data { get; set; }
}
