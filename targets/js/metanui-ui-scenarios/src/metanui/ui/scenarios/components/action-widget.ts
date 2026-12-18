import { Widget, type MountContext } from "metanui-ui/metanui/ui";

export class ActionWidget extends Widget {
  declare private readonly _onMount: (obj: MountContext) => void;

  constructor(onMount: (obj: MountContext) => void) {
    super();
    this._onMount = onMount;
  }

  override mount(context: MountContext): void {
    this._onMount(context);
  }
}
