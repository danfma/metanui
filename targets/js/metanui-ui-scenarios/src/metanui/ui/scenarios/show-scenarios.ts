import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import type { Exception } from "metano-runtime/system/exceptions/exception";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { Scenario, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Label, for_, group, show, type MountContext } from "metanui-ui/metanui/ui";
import { ActionWidget } from "./components/action-widget.js";
import { FakeHost } from "./fakes/fake-host.js";

export class ShowScenarios {
  static readonly all: Scenario[] = [new Scenario("show mounts the active branch and disposes the hidden one", ShowScenarios.showMountsTheActiveBranchAndDisposesTheHiddenOne), new Scenario("show keeps its branch while the condition result is unchanged", ShowScenarios.showKeepsItsBranchWhileTheConditionResultIsUnchanged), new Scenario("show without otherwise mounts nothing when false", ShowScenarios.showWithoutOtherwiseMountsNothingWhenFalse), new Scenario("show accepts an IReadable<bool> source directly", ShowScenarios.showAcceptsAReadableSourceDirectly), new Scenario("a branch that throws inside a boundary moves and hides with its region", ShowScenarios.aBranchThatThrowsInsideABoundaryMovesAndHidesWithItsRegion)];

  private constructor() { }

  private static showMountsTheActiveBranchAndDisposesTheHiddenOne(expect: IExpect): void {
    const host = new FakeHost();
    const on = Reactivity.signal(true);
    const count = Reactivity.signal(0);
    let disposals = 0;
    host.mount(group(new Label("before"), show(on, () => new ActionWidget((context: MountContext) => {
      Reactivity.onCleanup(() => disposals = (disposals + 1) | 0);
      new Label().bindTextRead(() => `on ${count.value}`).mount(context);
    }), () => new Label("off")), new Label("after")));
    expect.equal("label\"before\" label\"on 0\" label\"after\"", host.print(), "on");
    on.value = false;
    Reactivity.flush();
    expect.equal("label\"before\" label\"off\" label\"after\"", host.print(), "off");
    expect.equal(1, disposals, "the hidden branch is disposed");
    count.value = 1;
    on.value = true;
    Reactivity.flush();
    expect.equal("label\"before\" label\"on 1\" label\"after\"", host.print(), "on again");
    expect.equal(4, host.container.childCount, "three labels and the end anchor");
  }

  private static showKeepsItsBranchWhileTheConditionResultIsUnchanged(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(1);
    let mounts = 0;
    host.mount(show(() => count.value > 0, () => new ActionWidget((context: MountContext) => {
      mounts = (mounts + 1) | 0;
      new Label("positive").mount(context);
    }), null));
    count.value = 2;
    Reactivity.flush();
    expect.equal(1, mounts, "an unchanged condition keeps the branch");
  }

  private static showWithoutOtherwiseMountsNothingWhenFalse(expect: IExpect): void {
    const host = new FakeHost();
    const on = Reactivity.signal(false);
    host.mount(show(() => on.value, () => new Label("on"), null));
    expect.equal("", host.print(), "off");
    on.value = true;
    Reactivity.flush();
    expect.equal("label\"on\"", host.print(), "on");
  }

  private static showAcceptsAReadableSourceDirectly(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(0);
    const nonZero = Reactivity.computed(() => count.value !== 0);
    host.mount(show(nonZero, () => new Label("active"), () => new Label("zero")));
    expect.equal("label\"zero\"", host.print(), "initial");
    count.value = 3;
    Reactivity.flush();
    expect.equal("label\"active\"", host.print(), "updated via IReadable<bool>");
  }

  private static aBranchThatThrowsInsideABoundaryMovesAndHidesWithItsRegion(expect: IExpect): void {
    const host = new FakeHost();
    const items = Reactivity.signal<IReadOnlyList<string>>(List.adopt<string>(["a", "b"], { fixedSize: true }));
    const on = Reactivity.signal(false);
    const errors = new List<string>();
    Reactivity.errorBoundary(() => host.mount(for_<string>(items, (item: string) => group(new Label(item), show(on, () => new ActionWidget((context: MountContext) => {
      new Label(`${item}!`).mount(context);

      if (item === "a") {
        throw new InvalidOperationException("boom");
      }
    }), null)))), (error: Exception) => errors.add(error.message));
    on.value = true;
    Reactivity.flush();
    expect.equal("boom", [...errors].join(","), "routed to the boundary");
    items.value = List.adopt<string>(["b", "a"], { fixedSize: true });
    Reactivity.flush();
    expect.equal("label\"b\" label\"b!\" label\"a\" label\"a!\"", host.print(), "the partial branch moved with its item");
    on.value = false;
    Reactivity.flush();
    expect.equal("label\"b\" label\"a\"", host.print(), "both branches hidden");
  }
}
