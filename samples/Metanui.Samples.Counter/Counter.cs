using Metano.Annotations;
using Metanui.Reactive;
using Metanui.Ui;
using Metanui.Ui.Web;
using static Metanui.Ui.Web.Html;

namespace Metanui.Samples.Counter;

/// <summary>One counter: a label, its own count, and a remove button when the parent handles it.</summary>
/// <remarks><c>Build</c> is generated from <see cref="Render" /> (Metanui.Ui.Generators).</remarks>
public sealed partial class Counter : Component<Counter>
{
    public Prop<string> Label { get; set; } = "";

    /// <summary>Read once when the counter is built: without it, the counter has no remove button.</summary>
    public Action? OnRemove { get; set; }

    [Ignore] // Metano #856: until Ignore is inherited from Component.Render.
    protected override void Render()
    {
        var count = Reactivity.Signal(0);
        // Metano #849: `OnRemove is { } onRemove` on a delegate reports MS0045.
        var onRemove = OnRemove;

        using (Div(out var row))
        {
            row.ClassName = "counter";
            // Reads Label.Value and count.Value, so the generator binds the text: it follows both.
            Span($"{Label.Value}: {count.Value}");

            using (Button(out var minus))
            {
                minus.TextContent = "-1";
                minus.OnClick(() => count.Update(c => c - 1));
            }

            using (Button(out var plus))
            {
                plus.TextContent = "+1";
                plus.OnClick(() => count.Update(c => c + 1));
            }

            // No reactive read in the condition, so it stays a plain if, decided once at build time.
            if (onRemove is not null)
            {
                using (Button(out var remove))
                {
                    remove.TextContent = "remove";
                    remove.OnClick(onRemove);
                }
            }
        }
    }
}
