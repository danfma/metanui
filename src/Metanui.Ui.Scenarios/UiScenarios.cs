using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.Fakes;
using Metanui.Ui.Scenarios.RendererContract;

namespace Metanui.Ui.Scenarios;

/// <summary>
/// Every platform-neutral UI scenario: widgets, bindings, components, control flow, mounting,
/// plus the renderer contract checked against the fake renderer.
/// </summary>
public static class UiScenarios
{
    public static Scenario[] All { get; } =
    [
        .. WidgetScenarios.All,
        .. BindingScenarios.All,
        .. ComponentScenarios.All,
        .. ForScenarios.All,
        .. ShowScenarios.All,
        .. MountScenarios.All,
        .. RendererContractScenarios.For(
            "fake",
            () => new FakeWidgetRenderer(),
            new FakeWidgetRendererProbe()
        ),
    ];
}
