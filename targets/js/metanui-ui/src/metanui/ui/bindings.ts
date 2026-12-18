import type { IDisposable } from "metano-runtime";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import { SplitBinding } from "./binding/split-binding.js";

export function fused(write: () => void): IDisposable {
  return Reactivity.effect(() => {
    write();

    return true;
  }, noApply);
}

export function split<T>(compute: () => T, apply: (obj: T) => void): IDisposable {
  let $__r: any;

  return Reactivity.effect(compute, ($__r = new SplitBinding(apply), $__r.apply.bind($__r)));
}

function noApply(current: boolean, previous: boolean): void {
}
