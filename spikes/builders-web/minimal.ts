import { Button, Label, VStack } from "metanui-spike-builders/metanui/spike/builders/core";
import { WebApp } from "metanui-spike-builders/metanui/spike/builders/web";

WebApp.mount(
  new VStack(8).Children(new Label("Hi"), new Button("+1")),
  document.body,
);
