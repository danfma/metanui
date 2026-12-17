using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Minimal external DOM <c>Node</c> surface.</summary>
[External]
public interface Node
{
    Node InsertBefore(Node node, Node? child);

    Node RemoveChild(Node child);
}
