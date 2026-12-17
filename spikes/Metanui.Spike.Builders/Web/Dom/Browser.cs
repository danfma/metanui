using Metano.Annotations;
using Metano.Annotations.TypeScript;

namespace Metanui.Spike.Builders.Web.Dom;

/// <summary>Browser globals consumed by the Web renderer and microtask scheduler.</summary>
[External]
[NoContainer]
public static class Browser
{
    [Name("document")]
    public static Document Document => throw new NotSupportedException();

    [Name("queueMicrotask")]
    public static void QueueMicrotask(Action callback) => throw new NotSupportedException();
}
