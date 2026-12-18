import type { IDisposable } from "metano-runtime";
import { Scenario, ScenarioRunner, type IExpect } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { Label, fused, split, type MountContext } from "metanui-ui/metanui/ui";
import { ActionWidget } from "./components/action-widget.js";
import { ExpectedUiMessages } from "./expected-ui-messages.js";
import { FakeHost } from "./fakes/fake-host.js";

export class BindingScenarios {
  static readonly all: Scenario[] = [new Scenario("fused bind writes now and on every change", BindingScenarios.fusedBindWritesNowAndOnEveryChange), new Scenario("split bind writes in the apply and skips equal values", BindingScenarios.splitBindWritesInTheApplyAndSkipsEqualValues), new Scenario("a signal write in a fused bind throws", BindingScenarios.aSignalWriteInAFusedBindThrows), new Scenario("disposing a bind stops its writes", BindingScenarios.disposingABindStopsItsWrites)];

  private constructor() { }

  private static fusedBindWritesNowAndOnEveryChange(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(0);
    host.mount(new Label().bindTextRead(() => `n=${count.value}`));
    expect.equal("label\"n=0\"", host.print(), "written at once, before any flush");
    count.value = 1;
    Reactivity.flush();
    expect.equal("label\"n=1\"", host.print(), "after the change");
  }

  private static splitBindWritesInTheApplyAndSkipsEqualValues(expect: IExpect): void {
    const count = Reactivity.signal(0);
    let writes = 0;
    let last = "";
    Reactivity.rootVoid((_: () => void) => {
      split(() => count.value >= 0 ? "non-negative" : "negative", (sign: string) => {
        writes = (writes + 1) | 0;
        last = sign;
      });
    });
    expect.equal("", last, "nothing written before the flush");
    Reactivity.flush();
    expect.equal("non-negative", last, "first apply");
    count.value = 2;
    Reactivity.flush();
    expect.equal(1, writes, "an equal value is not written again");
    count.value = -1;
    Reactivity.flush();
    expect.equal("negative", last, "a different value is written");
    expect.equal(2, writes, "writes");
  }

  private static aSignalWriteInAFusedBindThrows(expect: IExpect): void {
    const target = Reactivity.signal(0);
    const error = ScenarioRunner.catch(() => fused(() => target.value = 1));
    expect.equal(ExpectedUiMessages.signalWriteInComputation, error?.message ?? null, "error");
  }

  private static disposingABindStopsItsWrites(expect: IExpect): void {
    const host = new FakeHost();
    const count = Reactivity.signal(0);
    let binding = null as IDisposable | null;
    host.mount(new ActionWidget((context: MountContext) => {
      const label = context.renderer.createLabel("", 0, false);
      binding = fused(() => context.renderer.setLabelText(label, `n=${count.value}`));
      context.insert(label);
    }));
    binding?.dispose();
    count.value = 1;
    Reactivity.flush();
    expect.equal("label\"n=0\"", host.print(), "unchanged after the disposal");
  }
}
