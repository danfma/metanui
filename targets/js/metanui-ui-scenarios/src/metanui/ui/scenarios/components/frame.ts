import { Component, Label, empty, group, type Widget } from "metanui-ui/metanui/ui";

export class Frame extends Component {
  declare private _content: Widget;

  constructor() {
    super();
    this._content = empty();
  }

  /** @internal */
  content(content: Widget): Frame {
    this._content = content;

    return this;
  }

  protected override build(): Widget {
    return group(new Label("before"), this._content, new Label("after"));
  }
}
