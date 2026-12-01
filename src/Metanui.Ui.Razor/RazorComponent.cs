using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Metanui.Ui.Razor;

/// <summary>
/// Design time only: the base the Razor editor sees for a Metanui component written in <c>.razor</c>, declared
/// once in <c>_Imports.razor</c> (<c>@inherits Metanui.Ui.Razor.RazorComponent</c>). It satisfies Razor
/// (<see cref="IComponent" />, <c>BuildRenderTree</c>), hides <see cref="ComponentBase" />'s lifecycle, which
/// Metanui would ignore, and declares the child content a Metanui component receives as <c>Content</c>.
/// </summary>
public abstract class RazorComponent : IComponent
{
    /// <summary>
    /// The children written between the component's tags. A Metanui build turns them into the component's
    /// <c>Content</c>, and <c>@ChildContent</c> in the markup into <c>Content?.Invoke()</c>.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The children, as on <c>Metanui.Ui.Component&lt;TSelf&gt;</c>.</summary>
    public Action? Content { get; set; }

    /// <summary>Razor writes the editor's view of the markup here; it never runs.</summary>
    protected virtual void BuildRenderTree(RenderTreeBuilder builder) { }

    void IComponent.Attach(RenderHandle renderHandle) { }

    Task IComponent.SetParametersAsync(ParameterView parameters) => Task.CompletedTask;
}
