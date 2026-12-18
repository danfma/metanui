using Metanui.Reactive;
using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.Components;
using Metanui.Ui.Scenarios.Fakes;
using static Metanui.Ui.Flow;

namespace Metanui.Ui.Scenarios;

/// <summary>Scenarios for <see cref="WidgetApp.Mount" />, error rollback, and root disposal.</summary>
public static class MountScenarios
{
    public static Scenario[] All { get; } =
    [
        new Scenario(
            "disposing the mount removes every node and stops the tree",
            DisposingTheMountRemovesEveryNodeAndStopsTheTree
        ),
        new Scenario(
            "a mount that throws leaves no node behind",
            AMountThatThrowsLeavesNoNodeBehind
        ),
        new Scenario(
            "a mount that throws keeps its error when a cleanup throws too",
            AMountThatThrowsKeepsItsErrorWhenACleanupThrowsToo
        ),
    ];

    private static void DisposingTheMountRemovesEveryNodeAndStopsTheTree(IExpect expect)
    {
        var host = new FakeHost();
        var count = Reactivity.Signal(0);
        var items = Reactivity.Signal<IReadOnlyList<string>>(["a", "b"]);
        var writes = 0;
        var cleanups = 0;

        var mounted = host.Mount(
            new ActionWidget(context =>
            {
                Reactivity.OnCleanup(() => cleanups++);

                Group(
                        new Label().BindText(() =>
                        {
                            writes++;

                            return $"{count.Value}";
                        }),
                        For(items, item => new Label(item)),
                        Show(() => count.Value >= 0, () => new Label("shown"))
                    )
                    .Mount(context);
            })
        );

        mounted.Dispose();
        count.Value = 1;
        Reactivity.Flush();

        expect.Equal(0, host.Container.ChildCount, "no node left, anchors included");
        expect.Equal(1, cleanups, "the tree is disposed");
        expect.Equal(1, writes, "no binding runs after the disposal");
    }

    private static void AMountThatThrowsLeavesNoNodeBehind(IExpect expect)
    {
        var host = new FakeHost();

        var error = ScenarioRunner.Catch(() =>
            host.Mount(
                new ActionWidget(context =>
                {
                    new Label("a").Mount(context);

                    throw new InvalidOperationException("boom");
                })
            )
        );

        expect.Equal("boom", error?.Message, "error");
        expect.Equal(0, host.Container.ChildCount, "no node left");
    }

    private static void AMountThatThrowsKeepsItsErrorWhenACleanupThrowsToo(IExpect expect)
    {
        var host = new FakeHost();
        var cleanups = 0;

        var error = ScenarioRunner.Catch(() =>
            host.Mount(
                new ActionWidget(context =>
                {
                    Reactivity.OnCleanup(() => cleanups++);
                    Reactivity.OnCleanup(() => throw new InvalidOperationException("cleanup"));
                    Reactivity.OnCleanup(() => cleanups++);
                    new Label("a").Mount(context);

                    throw new InvalidOperationException("boom");
                })
            )
        );

        expect.Equal("boom", error?.Message, "the mount's error wins");
        expect.Equal(2, cleanups, "the cleanups on both sides of the throwing one run");
        expect.Equal(0, host.Container.ChildCount, "no node left");
    }
}
