using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Metanui.Reactive;
using static Metanui.Ui.Flow;
using AvaloniaBorder = Avalonia.Controls.Border;
using AvaloniaButton = Avalonia.Controls.Button;
using AvaloniaCheckBox = Avalonia.Controls.CheckBox;
using AvaloniaGrid = Avalonia.Controls.Grid;

namespace Metanui.Ui.Avalonia.Tests;

public sealed class AvaloniaRendererTests
{
    [Test, NotInParallel]
    public void StackAppliesLayoutModifiersAndAlignsDynamicItems() =>
        HeadlessSession.Run(() =>
        {
            var host = new Panel();
            var items = Reactivity.Signal<IReadOnlyList<string>>(["one"]);

            using var mounted = WidgetApp.Mount(
                new VStack(spacing: 10)
                    .Padding(12, 16)
                    .Margin(4)
                    .Width(240)
                    .Height(180)
                    .Background("#101010")
                    .AlignCenter()
                    .Children(
                        new Label("static").FontSize(18).Bold().Foreground("#ffffff"),
                        For(items, item => new Label(item))
                    ),
                host,
                new AvaloniaWidgetRenderer()
            );

            var stack = (AvaloniaBorder)host.Children[0];
            var panel = (StackPanel)stack.Child!;
            var staticLabel = (TextBlock)panel.Children[0];

            AssertEqual(Orientation.Vertical, panel.Orientation);
            AssertEqual(10d, panel.Spacing);
            AssertEqual(new Thickness(16, 12, 16, 12), stack.Padding);
            AssertEqual(new Thickness(4), stack.Margin);
            AssertEqual(240d, stack.Width);
            AssertEqual(180d, stack.Height);
            AssertEqual(Color.Parse("#101010"), ((ISolidColorBrush)stack.Background!).Color);
            AssertEqual(18d, staticLabel.FontSize);
            AssertEqual(FontWeight.Bold, staticLabel.FontWeight);
            AssertEqual(
                Color.Parse("#ffffff"),
                ((ISolidColorBrush)TextElement.GetForeground(staticLabel)!).Color
            );
            AssertEqual(HorizontalAlignment.Center, staticLabel.HorizontalAlignment);

            items.Value = ["one", "two"];
            Reactivity.Flush();

            var labels = panel.Children.OfType<TextBlock>().ToArray();

            AssertEqual(3, labels.Length);
            AssertEqual("two", labels[2].Text);
            AssertEqual(HorizontalAlignment.Center, labels[2].HorizontalAlignment);
        });

    [Test, NotInParallel]
    public void GridAppliesTrackDefinitionsPlacementAndSpan() =>
        HeadlessSession.Run(() =>
        {
            var host = new Panel();

            using var mounted = WidgetApp.Mount(
                new Grid(rows: "Auto, 40", columns: "*, 2*, Auto", spacing: 6).Children(
                    new Label("a").Row(0).Column(0).ColumnSpan(2),
                    new Label("b").Row(1).Column(2).RowSpan(2)
                ),
                host,
                new AvaloniaWidgetRenderer()
            );

            var container = (AvaloniaBorder)host.Children[0];
            var grid = (AvaloniaGrid)container.Child!;
            var first = (TextBlock)grid.Children[0];
            var second = (TextBlock)grid.Children[1];

            AssertEqual(6d, grid.RowSpacing);
            AssertEqual(6d, grid.ColumnSpacing);
            AssertEqual(2, grid.RowDefinitions.Count);
            AssertTrue(grid.RowDefinitions[0].Height.IsAuto);
            AssertEqual(40d, grid.RowDefinitions[1].Height.Value);
            AssertEqual(3, grid.ColumnDefinitions.Count);
            AssertTrue(grid.ColumnDefinitions[0].Width.IsStar);
            AssertEqual(2d, grid.ColumnDefinitions[1].Width.Value);
            AssertTrue(grid.ColumnDefinitions[2].Width.IsAuto);
            AssertEqual(0, AvaloniaGrid.GetRow(first));
            AssertEqual(0, AvaloniaGrid.GetColumn(first));
            AssertEqual(2, AvaloniaGrid.GetColumnSpan(first));
            AssertEqual(1, AvaloniaGrid.GetRow(second));
            AssertEqual(2, AvaloniaGrid.GetColumn(second));
            AssertEqual(2, AvaloniaGrid.GetRowSpan(second));
        });

    [Test, NotInParallel]
    public void BorderHostsStaticChildAndDynamicShowBranch() =>
        HeadlessSession.Run(() =>
        {
            var host = new Panel();
            var shown = Reactivity.Signal(true);

            using var mounted = WidgetApp.Mount(
                new Border()
                    .BorderWidth(2)
                    .BorderColor("#224466")
                    .CornerRadius(8)
                    .Child(Show(shown, () => new Label("inside"), () => new Label("alt"))),
                host,
                new AvaloniaWidgetRenderer()
            );

            var border = (AvaloniaBorder)host.Children[0];
            var innerPanel = (Panel)border.Child!;

            AssertEqual(new Thickness(2), border.BorderThickness);
            AssertEqual(new CornerRadius(8), border.CornerRadius);
            AssertEqual(Color.Parse("#224466"), ((ISolidColorBrush)border.BorderBrush!).Color);
            AssertEqual("inside", ((TextBlock)innerPanel.Children[0]).Text);

            shown.Value = false;
            Reactivity.Flush();

            AssertEqual("alt", ((TextBlock)innerPanel.Children[0]).Text);
        });

    [Test, NotInParallel]
    public void TextInputAndCheckboxSupportTwoWayBindingsAndDisabledState() =>
        HeadlessSession.Run(() =>
        {
            var host = new Panel();
            var name = Reactivity.Signal("Ada");
            var active = Reactivity.Signal(true);

            using var mounted = WidgetApp.Mount(
                new HStack().Children(
                    new TextInput("Enter name").BindValue(name),
                    new Checkbox("Active").BindChecked(active),
                    new TextInput("Locked").BindValue(name).Disabled().Visible(false)
                ),
                host,
                new AvaloniaWidgetRenderer()
            );

            var stack = (AvaloniaBorder)host.Children[0];
            var panel = (StackPanel)stack.Child!;
            var editor = (TextBox)panel.Children[0];
            var check = (AvaloniaCheckBox)panel.Children[1];
            var locked = (TextBox)panel.Children[2];

            AssertEqual("Enter name", editor.PlaceholderText);
            AssertEqual("Ada", editor.Text);
            AssertTrue(check.IsChecked == true);
            AssertTrue(!locked.IsEnabled);
            AssertTrue(!locked.IsVisible);

            editor.Text = "Grace";
            check.IsChecked = false;
            Reactivity.Flush();

            AssertEqual("Grace", name.Peek());
            AssertEqual("Grace", locked.Text);
            AssertTrue(!active.Peek());

            name.Value = "Lin";
            active.Value = true;
            Reactivity.Flush();

            AssertEqual("Lin", editor.Text);
            AssertTrue(check.IsChecked == true);
        });

    [Test, NotInParallel]
    public void AvaloniaAppInstallsDispatcherSchedulerAndDisposesContentControl() =>
        HeadlessSession.Run(() =>
        {
            var host = new ContentControl();
            var text = Reactivity.Signal("first");
            var handle = AvaloniaApp.Mount(new Label().BindText(text), host);
            var panel = (Panel)host.Content!;
            var block = (TextBlock)panel.Children[0];

            AssertTrue(Reactivity.Scheduler is AvaloniaDispatcherScheduler);
            AssertEqual("first", block.Text);

            text.Value = "second";
            AssertEqual("first", block.Text);

            Dispatcher.UIThread.RunJobs();
            AssertEqual("second", block.Text);

            handle.Dispose();
            AssertTrue(host.Content is null);

            text.Value = "third";
            Dispatcher.UIThread.RunJobs();
            AssertEqual("second", block.Text);
        });

    [Test, NotInParallel]
    public void AvaloniaAppPreservesCustomHostScheduler() =>
        HeadlessSession.Run(() =>
        {
            var custom = new RecordingScheduler();

            Reactivity.UseScheduler(custom);

            var host = new Panel();

            using var handle = AvaloniaApp.Mount(new Label("kept"), host);

            AssertTrue(ReferenceEquals(custom, Reactivity.Scheduler));
        });

    [Test, NotInParallel]
    public void AvaloniaExtensionsApplyControlHooksAndClasses() =>
        HeadlessSession.Run(() =>
        {
            var host = new Panel();

            using var mounted = AvaloniaApp.Mount(
                new Label("styled")
                    .Classes("title", "accent", "")
                    .Control(control => control.Name = "hero-title"),
                host
            );

            var label = (TextBlock)host.Children[0];

            AssertEqual("hero-title", label.Name);
            AssertTrue(label.Classes.Contains("title"));
            AssertTrue(label.Classes.Contains("accent"));
            AssertEqual(2, label.Classes.Count);
        });

    [Test, NotInParallel]
    public void PortableWidgetTreeRunsInteractivelyInsideHeadlessSession() =>
        HeadlessSession.Run(() =>
        {
            var host = new ContentControl();

            using var mounted = AvaloniaApp.Mount(new PortableCounterBoard(), host);
            Dispatcher.UIThread.RunJobs();

            var rootPanel = (Panel)host.Content!;
            var board = rootPanel.Children[0];
            var toggle = FindAll<AvaloniaCheckBox>(board)[0];
            var summaryGrid = FindAll<AvaloniaGrid>(board)[0];
            var summaryHost = (Control)summaryGrid.Parent!;
            var addButton = FindButton(board, "Add counter");

            AssertTrue(toggle.IsChecked == true);
            AssertTrue(summaryHost.IsVisible);
            AssertEqual("In list: 0", FindText(summaryGrid, 1));
            AssertTrue(HasText(board, "No counters yet"));

            Click(addButton);
            Click(addButton);
            Dispatcher.UIThread.RunJobs();

            AssertEqual("In list: 2", FindText(summaryGrid, 1));
            AssertTrue(HasText(board, "Counters active"));
            AssertTrue(HasText(board, "#1: 0"));
            AssertTrue(HasText(board, "#2: 0"));

            var rows = FindAll<StackPanel>(board)
                .Where(row => row.Orientation == Orientation.Horizontal && HasButton(row, "+1"))
                .ToArray();

            AssertEqual(2, rows.Length);

            Click(FindButton(rows[1], "+1"));
            Click(FindButton(rows[1], "+1"));
            Dispatcher.UIThread.RunJobs();

            AssertTrue(HasText(rows[1], "#2: 2"));

            Click(FindButton(rows[0], "remove"));
            Dispatcher.UIThread.RunJobs();

            AssertEqual("In list: 1", FindText(summaryGrid, 1));
            AssertTrue(!HasText(board, "#1: 0"));
            AssertTrue(HasText(rows[1], "#2: 2"));

            toggle.IsChecked = false;
            Dispatcher.UIThread.RunJobs();

            AssertTrue(!summaryHost.IsVisible);
        });

    private static void Click(AvaloniaButton button) =>
        button.RaiseEvent(new RoutedEventArgs(AvaloniaButton.ClickEvent));

    private static AvaloniaButton FindButton(Control root, string text) =>
        FindAll<AvaloniaButton>(root).Single(button => button.Content?.ToString() == text);

    private static bool HasButton(Control root, string text) =>
        FindAll<AvaloniaButton>(root).Any(button => button.Content?.ToString() == text);

    private static bool HasText(Control root, string text) =>
        FindAll<TextBlock>(root).Any(block => block.Text == text);

    private static string FindText(AvaloniaGrid grid, int index) =>
        ((TextBlock)grid.Children[index]).Text ?? "";

    private static List<T> FindAll<T>(Control root)
        where T : Control
    {
        var matches = new List<T>();

        Collect(root, matches);

        return matches;
    }

    private static void Collect<T>(Control node, List<T> matches)
        where T : Control
    {
        if (node is T match)
        {
            matches.Add(match);
        }

        if (node is AvaloniaBorder border && border.Child is Control child)
        {
            Collect(child, matches);

            return;
        }

        if (node is Panel panel)
        {
            foreach (var item in panel.Children)
            {
                Collect(item, matches);
            }
        }
    }

    private static void AssertEqual<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, got {actual}");
        }
    }

    private static void AssertTrue(bool condition)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Expected condition to be true.");
        }
    }

    private sealed class RecordingScheduler : IFlushScheduler
    {
        public void Schedule(Action flush) => flush();
    }

    private sealed class PortableCounterBoard : Component
    {
        private readonly Signal<IReadOnlyList<int>> _ids = Reactivity.Signal<
            IReadOnlyList<int>
        >([]);
        private readonly Signal<bool> _showSummary = Reactivity.Signal(true);
        private int _nextId = 1;

        protected override Widget Build() =>
            new VStack(spacing: 8).Children(
                new Checkbox("Show summary").BindChecked(_showSummary),
                new Grid(rows: "Auto", columns: "Auto, *", spacing: 6)
                    .BindVisible(_showSummary)
                    .Children(
                        new Label("Summary:").Row(0).Column(0),
                        new Label().BindText(() => $"In list: {_ids.Value.Count}").Row(0).Column(1)
                    ),
                new Button("Add counter").OnClick(AddCounter),
                Show(
                    () => _ids.Value.Count == 0,
                    then: () => new Label("No counters yet"),
                    otherwise: () => new Label("Counters active")
                ),
                For(_ids, id => new PortableCounterRow(id, () => RemoveCounter(id)))
            );

        private void AddCounter()
        {
            var id = _nextId;

            _nextId++;
            _ids.Update(list => [.. list, id]);
        }

        private void RemoveCounter(int id) =>
            _ids.Update(list => [.. list.Where(entry => entry != id)]);
    }

    private sealed class PortableCounterRow(int id, Action onRemove) : Component
    {
        protected override Widget Build()
        {
            var count = Reactivity.Signal(0);

            return new HStack(spacing: 6).Children(
                new Label().BindText(() => $"#{id}: {count.Value}"),
                new Button("+1").OnClick(() => count.Update(value => value + 1)),
                new Button("remove").OnClick(onRemove)
            );
        }
    }
}
