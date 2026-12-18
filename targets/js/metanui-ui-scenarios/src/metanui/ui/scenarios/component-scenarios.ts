import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import { Scenario, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Label, for_, group, show } from "metanui-ui/metanui/ui";
import { Card } from "./components/card.js";
import { Frame } from "./components/frame.js";
import { FakeHost } from "./fakes/fake-host.js";

export class ComponentScenarios {
  static readonly all: Scenario[] = [new Scenario("a component takes a static value or a live reader", ComponentScenarios.aComponentTakesAStaticValueOrALiveReader), new Scenario("content lands inside the component's root element", ComponentScenarios.contentLandsInsideTheComponentsRootElement), new Scenario("content of a wrapper-less component lands between its siblings", ComponentScenarios.contentOfAWrapperLessComponentLandsBetweenItsSiblings), new Scenario("a component constructed inside a For item and a Show branch works", ComponentScenarios.aComponentConstructedInsideAForItemAndAShowBranchWorks), new Scenario("a live prop in a Show branch is bound again when the branch comes back", ComponentScenarios.aLivePropInAShowBranchIsBoundAgainWhenTheBranchComesBack)];

  private constructor() { }

  private static aComponentTakesAStaticValueOrALiveReader(expect: IExpect): void {
    const host = new FakeHost();
    const name = Reactivity.signal("Ada");
    host.mount(group(new Card().title("Static"), new Card().bindTitleSource(name), new Card().bindTitleRead(() => name.value + "!")));
    expect.equal("vstack(label\"Static\") vstack(label\"Ada\") vstack(label\"Ada!\")", host.print(), "before any flush");
    name.value = "Grace";
    Reactivity.flush();
    expect.equal("vstack(label\"Static\") vstack(label\"Grace\") vstack(label\"Grace!\")", host.print(), "after the change");
  }

  private static contentLandsInsideTheComponentsRootElement(expect: IExpect): void {
    const host = new FakeHost();
    host.mount(new Card().title("T").children(new Label("one"), new Label("two")));
    expect.equal("vstack(label\"T\" label\"one\" label\"two\")", host.print(), "tree");
  }

  private static contentOfAWrapperLessComponentLandsBetweenItsSiblings(expect: IExpect): void {
    const host = new FakeHost();
    host.mount(group(new Label("first"), new Frame().content(new Label("inside")), new Label("last")));
    expect.equal("label\"first\" label\"before\" label\"inside\" label\"after\" label\"last\"", host.print(), "no wrapper element");
    expect.equal(5, host.container.childCount, "no extra node");
  }

  private static aComponentConstructedInsideAForItemAndAShowBranchWorks(expect: IExpect): void {
    const host = new FakeHost();
    const items = Reactivity.signal<IReadOnlyList<string>>(List.adopt<string>(["a"], { fixedSize: true }));
    const suffix = Reactivity.signal("!");
    host.mount(group(for_<string>(items, (item: string) => group(new Card().title(item), new Card().bindTitleRead(() => item + suffix.value))), show(() => true, () => group(new Card().title("shown"), new Card().bindTitleRead(() => "shown" + suffix.value)), null)));
    expect.equal("vstack(label\"a\") vstack(label\"a!\") " + "vstack(label\"shown\") vstack(label\"shown!\")", host.print(), "initial");
    suffix.value = "?";
    Reactivity.flush();
    expect.equal("vstack(label\"a\") vstack(label\"a?\") " + "vstack(label\"shown\") vstack(label\"shown?\")", host.print(), "after the change");
  }

  private static aLivePropInAShowBranchIsBoundAgainWhenTheBranchComesBack(expect: IExpect): void {
    const host = new FakeHost();
    const on = Reactivity.signal(true);
    const name = Reactivity.signal("Ada");
    host.mount(show(on, () => new Card().bindTitleSource(name), null));
    expect.equal("vstack(label\"Ada\")", host.print(), "on");
    on.value = false;
    Reactivity.flush();
    name.value = "Grace";
    Reactivity.flush();
    expect.equal("", host.print(), "off");
    on.value = true;
    Reactivity.flush();
    expect.equal("vstack(label\"Grace\")", host.print(), "on again");
    name.value = "Ada";
    Reactivity.flush();
    expect.equal("vstack(label\"Ada\")", host.print(), "re-bound");
  }
}
