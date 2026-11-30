using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// Spike (fluent nodes): on a class of element factories (<c>Div(Action&lt;HTMLElement&gt;)</c>), makes the
/// generator add, for <c>Render</c> only, a factory with no argument (<c>Div()</c>) returning a fluent node:
/// one method per settable property of the element (taking a value, a signal, a computed or a reader) and
/// per event extension (<c>OnClick</c>). The render generator rewrites node chains into the builder form.
/// </summary>
[Ignore]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RenderNodesAttribute : Attribute;
