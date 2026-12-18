using Metano.Annotations.TypeScript;

namespace Metanui.Ui.Web.Dom;

/// <summary>Minimal external DOM <c>Document</c> surface.</summary>
[External]
public interface Document
{
    HTMLElement CreateElement(string tagName);

    Text CreateTextNode(string data);

    Comment CreateComment(string data);
}
