import { afterAll, afterEach } from "bun:test";
import type { IDisposable } from "metano-runtime";
import { ManualFlushScheduler, Reactivity } from "metanui-reactive/metanui/reactive";
import type { Widget } from "metanui-ui/metanui/ui";
import { WebApp } from "metanui-ui-web/metanui/ui/web";
import { type FakeNode, installFakeDocument } from "./fake-dom.ts";

/**
 * Attaches the shared mount fixture to the current test file: a fake document, and after each
 * test the disposal of every mounted widget tree and the reset of the core to a manual scheduler.
 */
export function attachMountFixture() {
  const fakeDocument = installFakeDocument();
  const mounted: IDisposable[] = [];

  afterEach(() => {
    for (const handle of mounted.splice(0)) {
      handle.dispose();
    }

    Reactivity.useScheduler(new ManualFlushScheduler());
    Reactivity.flush();
  });

  afterAll(() => {
    fakeDocument.uninstall();
  });

  return {
    container: () => fakeDocument.document.createElement("main"),

    mount(target: FakeNode, root: Widget): IDisposable {
      const handle = WebApp.mount(root, target as unknown as HTMLElement);

      mounted.push(handle);

      return handle;
    },
  };
}
