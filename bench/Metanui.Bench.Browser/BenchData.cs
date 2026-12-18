using Metanui.Reactive;

namespace Metanui.Bench.Browser;

/// <summary>Deterministic row generator matching the Vanilla and SolidJS benchmark harnesses.</summary>
public sealed class BenchData
{
    private static readonly string[] Adjectives =
    [
        "pretty",
        "large",
        "big",
        "small",
        "tall",
        "short",
        "long",
        "handsome",
        "plain",
        "quaint",
        "clean",
        "elegant",
        "easy",
        "angry",
        "crazy",
        "helpful",
        "mushy",
        "odd",
        "unsightly",
        "adorable",
        "important",
        "inexpensive",
        "cheap",
        "expensive",
        "fancy",
    ];

    private static readonly string[] Colours =
    [
        "red",
        "yellow",
        "blue",
        "green",
        "pink",
        "brown",
        "purple",
        "brown",
        "white",
        "black",
        "orange",
    ];

    private static readonly string[] Nouns =
    [
        "table",
        "chair",
        "house",
        "bbq",
        "desk",
        "car",
        "pony",
        "cookie",
        "sandwich",
        "burger",
        "pizza",
        "mouse",
        "keyboard",
    ];

    private int _nextId = 1;

    public BenchRow[] CreateRows(int count)
    {
        var result = new BenchRow[count];

        for (var index = 0; index < count; index++)
        {
            var id = _nextId++;
            var adj = Adjectives[id % Adjectives.Length];
            var colour = Colours[(id * 3) % Colours.Length];
            var noun = Nouns[(id * 7) % Nouns.Length];

            result[index] = new BenchRow(id, Reactivity.Signal($"{adj} {colour} {noun}"));
        }

        return result;
    }
}
