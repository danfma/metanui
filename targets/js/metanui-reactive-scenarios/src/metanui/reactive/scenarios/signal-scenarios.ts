import { HashCode, copyRecordWith, valueHashCode } from "metano-runtime";
import { InvalidOperationException } from "metano-runtime/system/exceptions/invalid-operation-exception";
import { Reactivity } from "metanui-reactive/metanui/reactive";
import type { IExpect } from "./i-expect.js";
import { ScenarioRunner } from "./scenario-runner.js";
import { Scenario } from "./scenario.js";

class SignalScenarios$CaseInsensitiveComparer {
  equals(x: string | null, y: string | null): boolean {
    return (x?.toLowerCase() ?? null) === (y?.toLowerCase() ?? null);
  }

  getHashCode(value: string): number {
    return valueHashCode(value.toLowerCase());
  }
}

class SignalScenarios$Point {
  declare readonly x: number;
  declare readonly y: number;

  constructor(x: number, y: number) {
    this.x = x;
    this.y = y;
  }

  equals(other: any): boolean {
    return other != null && Object.getPrototypeOf(other) === Object.getPrototypeOf(this) && this.x === other.x && this.y === other.y;
  }

  hashCode(): number {
    const hc = new HashCode();
    hc.add(this.x);
    hc.add(this.y);

    return hc.toHashCode();
  }

  with(overrides?: Partial<SignalScenarios$Point>): SignalScenarios$Point {
    return copyRecordWith<SignalScenarios$Point>(this, overrides);
  }

  toString(): string {
    return `Point { X = ${this.x}, Y = ${this.y} }`;
  }
}

export class SignalScenarios {
  static readonly all: Scenario[] = [new Scenario("signal reads its initial value", SignalScenarios.readsInitialValue), new Scenario("write is invisible until flush", SignalScenarios.writeIsInvisibleUntilFlush), new Scenario("last write wins", SignalScenarios.lastWriteWins), new Scenario("flush without writes is a no-op", SignalScenarios.flushWithoutWritesIsNoOp), new Scenario("custom comparer is used", SignalScenarios.customComparerIsUsed), new Scenario("update chains on the pending write", SignalScenarios.updateChainsOnPendingWrite), new Scenario("update builds on a plain write", SignalScenarios.updateBuildsOnPlainWrite), new Scenario("update inside a computation throws", SignalScenarios.updateInsideComputationThrows), new Scenario("update to an equal value is skipped", SignalScenarios.updateToEqualValueIsSkipped), new Scenario("signal and computed assign covariantly to IReadable", SignalScenarios.signalAndComputedAssignCovariantlyToIReadable)];

  private constructor() { }

  private static readsInitialValue(expect: IExpect): void {
    expect.equal(42, Reactivity.signal(42).value, "initial value");
    expect.equal(new SignalScenarios$Point(1, 2), Reactivity.signal(new SignalScenarios$Point(1, 2)).value, "record value");
  }

  private static writeIsInvisibleUntilFlush(expect: IExpect): void {
    const signal = Reactivity.signal(0);
    signal.value = 5;
    expect.equal(0, signal.value, "value before flush");
    expect.equal(0, signal.peek(), "peek before flush");
    Reactivity.flush();
    expect.equal(5, signal.value, "value after flush");
    expect.equal(5, signal.peek(), "peek after flush");
  }

  private static lastWriteWins(expect: IExpect): void {
    const signal = Reactivity.signal(0);
    signal.value = 1;
    signal.value = 2;
    signal.value = 3;
    Reactivity.flush();
    expect.equal(3, signal.value, "last write");
  }

  private static flushWithoutWritesIsNoOp(expect: IExpect): void {
    const signal = Reactivity.signal(7);
    Reactivity.flush();
    Reactivity.flush();
    expect.equal(7, signal.value, "value unchanged by empty flushes");
  }

  private static customComparerIsUsed(expect: IExpect): void {
    const signal = Reactivity.signal("a", new SignalScenarios$CaseInsensitiveComparer());
    signal.value = "A";
    Reactivity.flush();
    expect.equal("a", signal.value, "equal under the comparer keeps the committed value");
  }

  private static updateChainsOnPendingWrite(expect: IExpect): void {
    const count = Reactivity.signal(0);
    count.update((c: number) => (c + 1) | 0);
    count.update((c: number) => (c + 1) | 0);
    expect.equal(0, count.value, "value before flush");
    Reactivity.flush();
    expect.equal(2, count.value, "two updates in one tick");
  }

  private static updateBuildsOnPlainWrite(expect: IExpect): void {
    const count = Reactivity.signal(0);
    count.value = 10;
    count.update((c: number) => (c + 1) | 0);
    Reactivity.flush();
    expect.equal(11, count.value, "update after a plain write");
  }

  private static updateInsideComputationThrows(expect: IExpect): void {
    const target = Reactivity.signal(0);
    let updateRuns = 0;
    const writer = Reactivity.computed(() => {
      target.update((c: number) => {
        updateRuns = (updateRuns + 1) | 0;

        return (c + 1) | 0;
      });

      return 0;
    });
    const error = ScenarioRunner.catch(() => {
      writer.value;
    });
    expect.isTrue(error instanceof InvalidOperationException, "reading an updating computed throws");
    expect.equal(0, updateRuns, "update function never runs");
  }

  private static updateToEqualValueIsSkipped(expect: IExpect): void {
    const count = Reactivity.signal(5);
    let runs = 0;
    Reactivity.effect(() => count.value, (value: number, previous: number) => runs = (runs + 1) | 0);
    Reactivity.flush();
    const baseline = runs;
    count.update((c: number) => (c + 1) | 0);
    count.update((c: number) => (c - 1) | 0);
    Reactivity.flush();
    expect.equal(5, count.value, "value is unchanged");
    expect.equal(baseline, runs, "an update that nets out to the committed value notifies nothing");
  }

  private static signalAndComputedAssignCovariantlyToIReadable(expect: IExpect): void {
    const source = Reactivity.signal("hello");
    const derived = Reactivity.computed(() => `${source.value}!`);
    const readableSignal = source;
    const readableComputed = derived;
    expect.equal("hello", readableSignal.peek(), "signal peek through covariant IReadable");
    expect.equal("hello!", readableComputed.peek(), "computed peek through covariant IReadable");
    let seenSignal = null as string | null;
    let seenComputed = null as string | null;
    let peekRuns = 0;
    Reactivity.effect(() => readableSignal.value, (value: string | null, previous: string | null) => seenSignal = value);
    Reactivity.effect(() => readableComputed.value, (value: string | null, previous: string | null) => seenComputed = value);
    Reactivity.effect(() => {
      peekRuns = (peekRuns + 1) | 0;

      return readableSignal.peek();
    }, (value: string | null, previous: string | null) => {
    });
    Reactivity.flush();
    expect.equal("hello", seenSignal, "initial signal read through IReadable");
    expect.equal("hello!", seenComputed, "initial computed read through IReadable");
    expect.equal(1, peekRuns, "peek effect ran once initially");
    source.value = "world";
    Reactivity.flush();
    expect.equal("world", seenSignal, "updated signal read through IReadable");
    expect.equal("world!", seenComputed, "updated computed read through IReadable");
    expect.equal(1, peekRuns, "peek through IReadable stays untracked");
  }
}
