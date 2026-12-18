using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.RendererContract;

namespace Metanui.Ui.Avalonia.Tests;

public sealed class RendererContractTests
{
    [Test, MethodDataSource(nameof(Cases)), NotInParallel]
    public void Runs(Scenario scenario) =>
        HeadlessSession.Run(() => ScenarioRunner.Run(scenario, new ThrowingExpect()));

    public static IEnumerable<Func<Scenario>> Cases() =>
        RendererContractScenarios
            .For("avalonia", () => new AvaloniaWidgetRenderer(), new AvaloniaWidgetRendererProbe())
            .Select(scenario => (Func<Scenario>)(() => scenario));
}
