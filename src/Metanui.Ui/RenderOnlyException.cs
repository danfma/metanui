using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// Thrown on .NET by a shortcut meant for a component's <c>Render</c> override (a text element,
/// <c>KeyedBy</c>) when it is called at run time. The generator rewrites these calls into <c>Build</c>,
/// so they only run when written elsewhere, such as in a hand-written <c>Build</c>. For the web, Metano
/// refuses such a call at build time (MS0013: the shortcuts are <c>[Ignore]</c>d).
/// </summary>
[Ignore]
public sealed class RenderOnlyException()
    : NotSupportedException(
        "Render-only shortcut: write it in a component's Render, which the Metanui generator compiles into Build."
    );
