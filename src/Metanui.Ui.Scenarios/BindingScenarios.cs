using Metanui.Reactive;
using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.Components;
using Metanui.Ui.Scenarios.Fakes;

namespace Metanui.Ui.Scenarios;

/// <summary>Scenarios for fused and split reactive bindings.</summary>
public static class BindingScenarios
{
    public static Scenario[] All { get; } =
    [
        new Scenario(
            "fused bind writes now and on every change",
            FusedBindWritesNowAndOnEveryChange
        ),
        new Scenario(
            "split bind writes in the apply and skips equal values",
            SplitBindWritesInTheApplyAndSkipsEqualValues
        ),
        new Scenario("a signal write in a fused bind throws", ASignalWriteInAFusedBindThrows),
        new Scenario("disposing a bind stops its writes", DisposingABindStopsItsWrites),
    ];

    private static void FusedBindWritesNowAndOnEveryChange(IExpect expect)
    {
        var host = new FakeHost();
        var count = Reactivity.Signal(0);

        host.Mount(new Label().BindText(() => $"n={count.Value}"));

        expect.Equal("label\"n=0\"", host.Print(), "written at once, before any flush");

        count.Value = 1;
        Reactivity.Flush();

        expect.Equal("label\"n=1\"", host.Print(), "after the change");
    }

    private static void SplitBindWritesInTheApplyAndSkipsEqualValues(IExpect expect)
    {
        var count = Reactivity.Signal(0);
        var writes = 0;
        var last = "";

        Reactivity.Root(_ =>
        {
            Bindings.Split(
                () => count.Value >= 0 ? "non-negative" : "negative",
                sign =>
                {
                    writes++;
                    last = sign;
                }
            );
        });

        expect.Equal("", last, "nothing written before the flush");

        Reactivity.Flush();

        expect.Equal("non-negative", last, "first apply");

        count.Value = 2;
        Reactivity.Flush();

        expect.Equal(1, writes, "an equal value is not written again");

        count.Value = -1;
        Reactivity.Flush();

        expect.Equal("negative", last, "a different value is written");
        expect.Equal(2, writes, "writes");
    }

    private static void ASignalWriteInAFusedBindThrows(IExpect expect)
    {
        var target = Reactivity.Signal(0);
        var error = ScenarioRunner.Catch(() => Bindings.Fused(() => target.Value = 1));

        expect.Equal(ExpectedUiMessages.SignalWriteInComputation, error?.Message, "error");
    }

    private static void DisposingABindStopsItsWrites(IExpect expect)
    {
        var host = new FakeHost();
        var count = Reactivity.Signal(0);
        IDisposable? binding = null;

        host.Mount(
            new ActionWidget(context =>
            {
                var label = context.Renderer.CreateLabel("", 0, false);

                binding = Bindings.Fused(() =>
                    context.Renderer.SetLabelText(label, $"n={count.Value}")
                );

                context.Insert(label);
            })
        );

        binding?.Dispose();
        count.Value = 1;
        Reactivity.Flush();

        expect.Equal("label\"n=0\"", host.Print(), "unchanged after the disposal");
    }
}
