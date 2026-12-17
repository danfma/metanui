namespace Metanui.Reactive.Scenarios;

/// <summary>Scenarios for <see cref="Signal{T}" />.</summary>
public static class SignalScenarios
{
    public static Scenario[] All { get; } =
    [
        new Scenario("signal reads its initial value", ReadsInitialValue),
        new Scenario("write is invisible until flush", WriteIsInvisibleUntilFlush),
        new Scenario("last write wins", LastWriteWins),
        new Scenario("flush without writes is a no-op", FlushWithoutWritesIsNoOp),
        new Scenario("custom comparer is used", CustomComparerIsUsed),
        new Scenario("update chains on the pending write", UpdateChainsOnPendingWrite),
        new Scenario("update builds on a plain write", UpdateBuildsOnPlainWrite),
        new Scenario("update inside a computation throws", UpdateInsideComputationThrows),
        new Scenario("update to an equal value is skipped", UpdateToEqualValueIsSkipped),
        new Scenario(
            "signal and computed assign covariantly to IReadable",
            SignalAndComputedAssignCovariantlyToIReadable
        ),
    ];

    private static void ReadsInitialValue(IExpect expect)
    {
        expect.Equal(42, Reactivity.Signal(42).Value, "initial value");
        expect.Equal(new Point(1, 2), Reactivity.Signal(new Point(1, 2)).Value, "record value");
    }

    private static void WriteIsInvisibleUntilFlush(IExpect expect)
    {
        var signal = Reactivity.Signal(0);

        signal.Value = 5;

        expect.Equal(0, signal.Value, "value before flush");
        expect.Equal(0, signal.Peek(), "peek before flush");

        Reactivity.Flush();

        expect.Equal(5, signal.Value, "value after flush");
        expect.Equal(5, signal.Peek(), "peek after flush");
    }

    private static void LastWriteWins(IExpect expect)
    {
        var signal = Reactivity.Signal(0);

        signal.Value = 1;
        signal.Value = 2;
        signal.Value = 3;
        Reactivity.Flush();

        expect.Equal(3, signal.Value, "last write");
    }

    private static void FlushWithoutWritesIsNoOp(IExpect expect)
    {
        var signal = Reactivity.Signal(7);

        Reactivity.Flush();
        Reactivity.Flush();

        expect.Equal(7, signal.Value, "value unchanged by empty flushes");
    }

    private static void CustomComparerIsUsed(IExpect expect)
    {
        var signal = Reactivity.Signal("a", new CaseInsensitiveComparer());

        signal.Value = "A";
        Reactivity.Flush();

        expect.Equal("a", signal.Value, "equal under the comparer keeps the committed value");
    }

    private static void UpdateChainsOnPendingWrite(IExpect expect)
    {
        var count = Reactivity.Signal(0);

        count.Update(c => c + 1);
        count.Update(c => c + 1);

        expect.Equal(0, count.Value, "value before flush");

        Reactivity.Flush();

        expect.Equal(2, count.Value, "two updates in one tick");
    }

    private static void UpdateBuildsOnPlainWrite(IExpect expect)
    {
        var count = Reactivity.Signal(0);

        count.Value = 10;
        count.Update(c => c + 1);
        Reactivity.Flush();

        expect.Equal(11, count.Value, "update after a plain write");
    }

    private static void UpdateInsideComputationThrows(IExpect expect)
    {
        var target = Reactivity.Signal(0);
        var updateRuns = 0;

        var writer = Reactivity.Computed(() =>
        {
            target.Update(c =>
            {
                updateRuns++;

                return c + 1;
            });

            return 0;
        });

        var error = ScenarioRunner.Catch(() => _ = writer.Value);

        expect.IsTrue(error is InvalidOperationException, "reading an updating computed throws");
        expect.Equal(0, updateRuns, "update function never runs");
    }

    private static void UpdateToEqualValueIsSkipped(IExpect expect)
    {
        var count = Reactivity.Signal(5);
        var runs = 0;

        Reactivity.Effect(() => count.Value, (value, previous) => runs++);

        Reactivity.Flush();

        var baseline = runs;

        count.Update(c => c + 1);
        count.Update(c => c - 1);
        Reactivity.Flush();

        expect.Equal(5, count.Value, "value is unchanged");

        expect.Equal(
            baseline,
            runs,
            "an update that nets out to the committed value notifies nothing"
        );
    }

    private static void SignalAndComputedAssignCovariantlyToIReadable(IExpect expect)
    {
        var source = Reactivity.Signal("hello");
        var derived = Reactivity.Computed(() => $"{source.Value}!");

        IReadable<string?> readableSignal = source;
        IReadable<string?> readableComputed = derived;

        expect.Equal("hello", readableSignal.Peek(), "signal peek through covariant IReadable");
        expect.Equal(
            "hello!",
            readableComputed.Peek(),
            "computed peek through covariant IReadable"
        );

        string? seenSignal = null;
        string? seenComputed = null;
        var peekRuns = 0;

        Reactivity.Effect(() => readableSignal.Value, (value, previous) => seenSignal = value);
        Reactivity.Effect(() => readableComputed.Value, (value, previous) => seenComputed = value);

        Reactivity.Effect(
            () =>
            {
                peekRuns++;

                return readableSignal.Peek();
            },
            (value, previous) => { }
        );

        Reactivity.Flush();

        expect.Equal("hello", seenSignal, "initial signal read through IReadable");
        expect.Equal("hello!", seenComputed, "initial computed read through IReadable");
        expect.Equal(1, peekRuns, "peek effect ran once initially");

        source.Value = "world";
        Reactivity.Flush();

        expect.Equal("world", seenSignal, "updated signal read through IReadable");
        expect.Equal("world!", seenComputed, "updated computed read through IReadable");
        expect.Equal(1, peekRuns, "peek through IReadable stays untracked");
    }

    private sealed class CaseInsensitiveComparer : IEqualityComparer<string>
    {
        public bool Equals(string? x, string? y) => x?.ToLowerInvariant() == y?.ToLowerInvariant();

        public int GetHashCode(string value) => value.ToLowerInvariant().GetHashCode();
    }

    private sealed record Point(int X, int Y);
}
