import { implementsInterface, type InterfaceType } from "metano-runtime";

export interface IReadable<T> {
  readonly value: T;
  peek(): T;
}

export const IReadable$runtimeType: InterfaceType<IReadable<unknown>> = {
  kind: "interface",
  name: "IReadable`1",
  fullName: "Metanui.Reactive.IReadable`1",
  namespace: "Metanui.Reactive",
  baseInterfaces: [],
  plainImplementers: [],
  test: (v: unknown): v is IReadable<unknown> => implementsInterface(v, IReadable$runtimeType),
};
