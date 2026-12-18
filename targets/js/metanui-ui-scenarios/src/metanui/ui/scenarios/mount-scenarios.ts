import { throwError } from "metano-runtime";
import { List, type IReadOnlyList } from "metano-runtime/system/collections";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { Scenario, ScenarioRunner, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Label, for_, group, show, type MountContext } from "metanui-ui/metanui/ui";
import { ActionWidget } from "./components/action-widget.js";
import { FakeHost } from "./fakes/fake-host.js";

export class MountScenarios {
  static readonly all: Scenario[] = [new Scenario("disposing the mount removes every node and stops the tree", MountScenarios.disposingTheMountRemovesEveryNodeAndStopsTheTree), new Scenario("a mount that throws leaves no node behind", MountScenarios.aMountThatThrowsLeavesNoNodeBehind), new Scenario("a mount that throws keeps its error when a cleanup throws too", MountScenarios.aMountThatThrowsKeepsItsErrorWhenACleanupThrowsToo)];

  private constructor() { }

  private static disposingTheMountRemovesEveryNodeAndStopsTheTree(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(0);
    const items = Reactivity.signal<IReadOnlyList<string>>(List.adopt<string>(["a", "b"], { fixedSize: true }));
    let writes = 0;
    let cleanups = 0;
    const mounted = host.mount(new ActionWidget((context: MountContext) => {
      Reactivity.onCleanup(() => cleanups = (cleanups + 1) | 0);
      group(new Label().bindTextRead(() => {
        writes = (writes + 1) | 0;

        return `${count.value}`;
      }), for_<string>(items, (item: string) => new Label(item)), show(() => count.value >= 0, () => new Label("shown"), null)).mount(context);
    }));
    mounted.dispose();
    count.value = 1;
    Reactivity.flush();
    expect.equal(0, host.container.childCount, "no node left, anchors included");
    expect.equal(1, cleanups, "the tree is disposed");
    expect.equal(1, writes, "no binding runs after the disposal");
  }

  private static aMountThatThrowsLeavesNoNodeBehind(expect: IExpect): void {
    const host = new FakeHost();
    const error = ScenarioRunner.catch(() => host.mount(new ActionWidget((context: MountContext) => {
      new Label("a").mount(context);
      throw new InvalidOperationException("boom");
    })));
    expect.equal("boom", error?.message ?? null, "error");
    expect.equal(0, host.container.childCount, "no node left");
  }

  private static aMountThatThrowsKeepsItsErrorWhenACleanupThrowsToo(expect: IExpect): void {
    const host = new FakeHost();
    let cleanups = 0;
    const error = ScenarioRunner.catch(() => host.mount(new ActionWidget((context: MountContext) => {
      Reactivity.onCleanup(() => cleanups = (cleanups + 1) | 0);
      Reactivity.onCleanup(() => throwError(new InvalidOperationException("cleanup")));
      Reactivity.onCleanup(() => cleanups = (cleanups + 1) | 0);
      new Label("a").mount(context);
      throw new InvalidOperationException("boom");
    })));
    expect.equal("boom", error?.message ?? null, "the mount's error wins");
    expect.equal(2, cleanups, "the cleanups on both sides of the throwing one run");
    expect.equal(0, host.container.childCount, "no node left");
  }
}
