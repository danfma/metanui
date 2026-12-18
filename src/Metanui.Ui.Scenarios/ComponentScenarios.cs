using Metanui.Reactive;
using Metanui.Reactive.Scenarios;
using Metanui.Ui.Scenarios.Components;
using Metanui.Ui.Scenarios.Fakes;
using static Metanui.Ui.Flow;

namespace Metanui.Ui.Scenarios;

/// <summary>Scenarios for custom components: static/live props, child composition, and control flow.</summary>
public static class ComponentScenarios
{
    public static Scenario[] All { get; } =
    [
        new Scenario(
            "a component takes a static value or a live reader",
            AComponentTakesAStaticValueOrALiveReader
        ),
        new Scenario(
            "content lands inside the component's root element",
            ContentLandsInsideTheComponentsRootElement
        ),
        new Scenario(
            "content of a wrapper-less component lands between its siblings",
            ContentOfAWrapperLessComponentLandsBetweenItsSiblings
        ),
        new Scenario(
            "a component constructed inside a For item and a Show branch works",
            AComponentConstructedInsideAForItemAndAShowBranchWorks
        ),
        new Scenario(
            "a live prop in a Show branch is bound again when the branch comes back",
            ALivePropInAShowBranchIsBoundAgainWhenTheBranchComesBack
        ),
    ];

    private static void AComponentTakesAStaticValueOrALiveReader(IExpect expect)
    {
        var host = new FakeHost();
        var name = Reactivity.Signal("Ada");

        host.Mount(
            Group(
                new Card().Title("Static"),
                new Card().BindTitle(name),
                new Card().BindTitle(() => name.Value + "!")
            )
        );

        expect.Equal(
            "vstack(label\"Static\") vstack(label\"Ada\") vstack(label\"Ada!\")",
            host.Print(),
            "before any flush"
        );

        name.Value = "Grace";
        Reactivity.Flush();

        expect.Equal(
            "vstack(label\"Static\") vstack(label\"Grace\") vstack(label\"Grace!\")",
            host.Print(),
            "after the change"
        );
    }

    private static void ContentLandsInsideTheComponentsRootElement(IExpect expect)
    {
        var host = new FakeHost();

        host.Mount(new Card().Title("T").Children(new Label("one"), new Label("two")));

        expect.Equal("vstack(label\"T\" label\"one\" label\"two\")", host.Print(), "tree");
    }

    private static void ContentOfAWrapperLessComponentLandsBetweenItsSiblings(IExpect expect)
    {
        var host = new FakeHost();

        host.Mount(
            Group(new Label("first"), new Frame().Content(new Label("inside")), new Label("last"))
        );

        expect.Equal(
            "label\"first\" label\"before\" label\"inside\" label\"after\" label\"last\"",
            host.Print(),
            "no wrapper element"
        );

        expect.Equal(5, host.Container.ChildCount, "no extra node");
    }

    private static void AComponentConstructedInsideAForItemAndAShowBranchWorks(IExpect expect)
    {
        var host = new FakeHost();
        var items = Reactivity.Signal<IReadOnlyList<string>>(["a"]);
        var suffix = Reactivity.Signal("!");

        host.Mount(
            Group(
                For(items, item =>
                    Group(new Card().Title(item), new Card().BindTitle(() => item + suffix.Value))
                ),
                Show(
                    () => true,
                    () =>
                        Group(
                            new Card().Title("shown"),
                            new Card().BindTitle(() => "shown" + suffix.Value)
                        )
                )
            )
        );

        expect.Equal(
            "vstack(label\"a\") vstack(label\"a!\") "
                + "vstack(label\"shown\") vstack(label\"shown!\")",
            host.Print(),
            "initial"
        );

        suffix.Value = "?";
        Reactivity.Flush();

        expect.Equal(
            "vstack(label\"a\") vstack(label\"a?\") "
                + "vstack(label\"shown\") vstack(label\"shown?\")",
            host.Print(),
            "after the change"
        );
    }

    private static void ALivePropInAShowBranchIsBoundAgainWhenTheBranchComesBack(IExpect expect)
    {
        var host = new FakeHost();
        var on = Reactivity.Signal(true);
        var name = Reactivity.Signal("Ada");

        host.Mount(Show(on, () => new Card().BindTitle(name)));

        expect.Equal("vstack(label\"Ada\")", host.Print(), "on");

        on.Value = false;
        Reactivity.Flush();
        name.Value = "Grace";
        Reactivity.Flush();

        expect.Equal("", host.Print(), "off");

        on.Value = true;
        Reactivity.Flush();

        expect.Equal("vstack(label\"Grace\")", host.Print(), "on again");

        name.Value = "Ada";
        Reactivity.Flush();

        expect.Equal("vstack(label\"Ada\")", host.Print(), "re-bound");
    }
}
