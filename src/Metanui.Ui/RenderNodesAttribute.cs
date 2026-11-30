using Metano.Annotations;

namespace Metanui.Ui;

/// <summary>
/// On a <c>partial</c> class of element factories (<c>Div(Action&lt;HTMLElement&gt;)</c>), makes the
/// Metanui generator add the fluent node surface for a component's <c>Render</c>: a factory with no
/// argument per element factory (<c>Div()</c>), returning a node whose modifiers configure the element
/// (<c>Div().ClassName("row")</c>). The render generator rewrites node chains into the builder form, so
/// nothing of the surface runs or is transpiled.
/// </summary>
[Ignore]
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RenderNodesAttribute : Attribute;
