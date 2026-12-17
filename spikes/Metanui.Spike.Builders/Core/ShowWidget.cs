using Metanui.Reactive;

namespace Metanui.Spike.Builders.Core;

/// <summary>Conditionally mounts one of two branches under its own reactive root, swapping only when the condition changes.</summary>
internal sealed class ShowWidget(Func<bool> when, Func<Widget> then, Func<Widget>? otherwise)
    : Widget
{
    public override void Mount(MountContext context)
    {
        var anchor = context.Renderer.CreateAnchor();
        var region = new ShowRegion(context.Renderer, context.Parent, anchor);
        var condition = Reactivity.Computed(when);

        context.InsertRegion(region, anchor);
        Reactivity.OnCleanup(region.RemoveEnd);
        Bindings.Fused(() => region.Present(context, condition.Value ? then : otherwise));
    }

    private sealed class ShowRegion(IWidgetRenderer renderer, object parent, object end)
        : Region(renderer, parent)
    {
        private Fragment? _branch;

        internal override object? FirstNode => _branch?.FirstNode ?? end;

        internal override void MoveBefore(object? anchor)
        {
            _branch?.MoveBefore(anchor);
            Renderer.Insert(Parent, end, anchor);
        }

        internal void Present(MountContext context, Func<Widget>? branch)
        {
            _branch = null;

            if (branch is not null)
            {
                Reactivity.Root(_ => BuildBranch(context, branch));
            }
        }

        internal void RemoveEnd() => Renderer.Remove(Parent, end);

        private void BuildBranch(MountContext context, Func<Widget> branch)
        {
            var fragment = new Fragment(Renderer, Parent, null);

            _branch = fragment;
            Reactivity.OnCleanup(fragment.Remove);
            branch().Mount(context.ForRegion(end, fragment));
        }
    }
}
