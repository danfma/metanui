// Minimal bundle entry for tree-shaking verification: only VStack, Label, and Button.
import { Button, Label, VStack } from "metanui-ui/metanui/ui";
import { WebApp } from "metanui-ui-web/metanui/ui/web";

WebApp.mount(
  new VStack(8).children(new Label("Hi"), new Button("+1").onClick(() => {})),
  document.body,
);
