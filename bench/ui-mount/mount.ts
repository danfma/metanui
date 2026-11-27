import { installFakeDocument } from "metanui-fake-dom";
import { ManualFlushScheduler, Reactivity } from "metanui-reactive/metanui/reactive";
import { CounterApp } from "metanui-samples-counter/metanui/samples/counter";
import { WebApp } from "metanui-ui-web/metanui/ui/web";
import { median } from "../statistics.ts";

// Spike bench (render generator): mounts and disposes 10,000 sample counters on the fake DOM, so it
// measures the runtime's own cost (closures, scopes, bindings), not a browser's DOM.
// Run once per build style: set MetanuiBuildStyle (Builder or Flat) in the sample's csproj (not with
// -p: Metano would not see it), `dotnet build samples/Metanui.Samples.Counter`, then
// `bun bench/ui-mount/mount.ts`.

const counters = 10_000;
const warmups = 20;
const samples = 40;
const { document } = installFakeDocument();

Reactivity.useScheduler(new ManualFlushScheduler());

const mountOnce = () => {
  const container = document.createElement("main") as unknown as HTMLElement;
  const started = performance.now();
  const view = WebApp.render(() => CounterApp.buildCounters(counters), container);
  const elapsed = performance.now() - started;

  view.dispose();
  Reactivity.flush();

  return elapsed;
};

for (let index = 0; index < warmups; index++) {
  mountOnce();
}

const times = Array.from({ length: samples }, mountOnce);

console.log(`mount ${counters} counters: median ${median(times).toFixed(2)} ms over ${samples} samples`);
