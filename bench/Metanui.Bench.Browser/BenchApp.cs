using Metanui.Reactive;
using Metanui.Ui;
using Metanui.Ui.Web;
using Metanui.Ui.Web.Dom;
using static Metanui.Ui.Flow;

namespace Metanui.Bench.Browser;

/// <summary>Root browser benchmark entry mounting the 9 keyed DOM workloads via <see cref="WebApp" />.</summary>
public static class BenchApp
{
    public static IDisposable Start(HTMLElement container) => WebApp.Mount(Build(), container);

    public static Widget Build() => new BenchBoard();

    private sealed class BenchBoard : Component
    {
        private readonly BenchData _data = new();
        private readonly Signal<IReadOnlyList<BenchRow>> _rows = Reactivity.Signal<
            IReadOnlyList<BenchRow>
        >([]);
        private readonly Signal<int> _selected = Reactivity.Signal(0);

        protected override Widget Build() =>
            new VStack(spacing: 12)
                .Class("bench-app")
                .Children(
                    new HStack(spacing: 8)
                        .Class("toolbar")
                        .Children(
                            new Button("Create 1,000 rows").Attr("id", "run").OnClick(RunThousand),
                            new Button("Create 10,000 rows")
                                .Attr("id", "runlots")
                                .OnClick(RunTenThousand),
                            new Button("Append 1,000 rows")
                                .Attr("id", "add")
                                .OnClick(AppendThousand),
                            new Button("Update every 10th row")
                                .Attr("id", "update")
                                .OnClick(UpdateEveryTenth),
                            new Button("Clear").Attr("id", "clear").OnClick(ClearRows),
                            new Button("Swap Rows").Attr("id", "swaprows").OnClick(SwapRows)
                        ),
                    new VStack(spacing: 4)
                        .Attr("id", "tbody")
                        .Children(
                            For(
                                _rows,
                                key: row => row.Id,
                                item: row =>
                                    new HStack(spacing: 8)
                                        .BindClass(() =>
                                            _selected.Value == row.Id ? "row danger" : "row"
                                        )
                                        .Children(
                                            new Label(row.Id.ToString()).Class("col-id"),
                                            new Button()
                                                .Class("col-label")
                                                .BindText(row.Label)
                                                .OnClick(() => _selected.Value = row.Id),
                                            new Button("x")
                                                .Class("col-remove")
                                                .OnClick(() => RemoveRow(row.Id))
                                        )
                            )
                        )
                );

        private void RunThousand()
        {
            _selected.Value = 0;
            _rows.Value = _data.CreateRows(1000);
        }

        private void RunTenThousand()
        {
            _selected.Value = 0;
            _rows.Value = _data.CreateRows(10000);
        }

        private void AppendThousand()
        {
            var added = _data.CreateRows(1000);

            _rows.Update(existing => AppendArray(existing, added));
        }

        private void UpdateEveryTenth()
        {
            var list = _rows.Peek();

            for (var index = 0; index < list.Count; index += 10)
            {
                list[index].Label.Update(text => $"{text} !!!");
            }
        }

        private void ClearRows()
        {
            _selected.Value = 0;
            _rows.Value = [];
        }

        private void SwapRows() =>
            _rows.Update(existing =>
            {
                if (existing.Count <= 998)
                {
                    return existing;
                }

                var copy = new BenchRow[existing.Count];

                for (var index = 0; index < existing.Count; index++)
                {
                    copy[index] = existing[index];
                }

                (copy[1], copy[998]) = (copy[998], copy[1]);

                return copy;
            });

        private void RemoveRow(int id) => _rows.Update(existing => RemoveFromArray(existing, id));

        private static BenchRow[] AppendArray(IReadOnlyList<BenchRow> existing, BenchRow[] added)
        {
            var copy = new BenchRow[existing.Count + added.Length];

            for (var index = 0; index < existing.Count; index++)
            {
                copy[index] = existing[index];
            }

            for (var offset = 0; offset < added.Length; offset++)
            {
                copy[existing.Count + offset] = added[offset];
            }

            return copy;
        }

        private static IReadOnlyList<BenchRow> RemoveFromArray(
            IReadOnlyList<BenchRow> existing,
            int id
        )
        {
            var targetIndex = -1;

            for (var index = 0; index < existing.Count; index++)
            {
                if (existing[index].Id == id)
                {
                    targetIndex = index;

                    break;
                }
            }

            if (targetIndex < 0)
            {
                return existing;
            }

            var copy = new BenchRow[existing.Count - 1];

            for (var index = 0; index < targetIndex; index++)
            {
                copy[index] = existing[index];
            }

            for (var index = targetIndex + 1; index < existing.Count; index++)
            {
                copy[index - 1] = existing[index];
            }

            return copy;
        }
    }
}
