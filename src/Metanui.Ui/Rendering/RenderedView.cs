using Metanui.Reactive;
using Metanui.Ui.Building;
using Metanui.Ui.Regions;

namespace Metanui.Ui.Rendering;

/// <summary>A view rendered into a container; disposing it disposes the tree and removes its nodes.</summary>
internal sealed class RenderedView(Action disposeRoot) : IDisposable
{
    /// <summary>
    /// Builds <paramref name="build" /> into <paramref name="container" /> under a new root. When the
    /// build throws, the root is disposed, so no node or binding is left behind.
    /// </summary>
    internal static IDisposable Start(Action build, object container, INodePort port) =>
        Reactivity.Root<IDisposable>(disposeRoot =>
        {
            var view = new RenderedView(disposeRoot);
            var topLevel = new Fragment(port, container, null);

            Reactivity.OnCleanup(topLevel.Remove);

            try
            {
                Builder.Run(port, container, null, topLevel, build);
            }
            catch
            {
                DisposeAfterFailedBuild(view);

                throw;
            }

            return view;
        });

    public void Dispose() => disposeRoot();

    /// <summary>
    /// Disposes the view of a build that threw, so the caller's <c>throw;</c> keeps the build's error.
    /// The disposal runs every cleanup even when one throws (<c>Teardown</c> keeps the first error and
    /// goes on); a cleanup error it rethrows at once is dropped here. One the reactive core defers
    /// (inside a flush, a computation or a boundary) still surfaces later, as spec 4.5 says.
    /// </summary>
    private static void DisposeAfterFailedBuild(RenderedView view)
    {
        try
        {
            view.Dispose();
        }
        catch (Exception)
        {
            // Dropped on purpose: the caller rethrows the build's error.
        }
    }
}
