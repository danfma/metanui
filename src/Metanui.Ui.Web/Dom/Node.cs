using Metano.Annotations.TypeScript;

namespace Metanui.Ui.Web.Dom;

/// <summary>Minimal external DOM <c>Node</c> surface.</summary>
[External]
public interface Node
{
    Node? FirstChild { get; }

    Node InsertBefore(Node node, Node? child);

    Node RemoveChild(Node child);
}
