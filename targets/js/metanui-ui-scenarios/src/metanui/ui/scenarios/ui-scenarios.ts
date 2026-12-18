import type { Scenario } from "metanui-reactive-scenarios/metanui/reactive/scenarios";
import { BindingScenarios } from "./binding-scenarios.js";
import { ComponentScenarios } from "./component-scenarios.js";
import { FakeWidgetRendererProbe } from "./fakes/fake-widget-renderer-probe.js";
import { FakeWidgetRenderer } from "./fakes/fake-widget-renderer.js";
import { ForScenarios } from "./for-scenarios.js";
import { MountScenarios } from "./mount-scenarios.js";
import { RendererContractScenarios } from "./renderer-contract/renderer-contract-scenarios.js";
import { ShowScenarios } from "./show-scenarios.js";
import { WidgetScenarios } from "./widget-scenarios.js";

export class UiScenarios {
  static readonly all: Scenario[] = [...WidgetScenarios.all, ...BindingScenarios.all, ...ComponentScenarios.all, ...ForScenarios.all, ...ShowScenarios.all, ...MountScenarios.all, ...RendererContractScenarios.for("fake", () => new FakeWidgetRenderer(), new FakeWidgetRendererProbe())];

  private constructor() { }
}
