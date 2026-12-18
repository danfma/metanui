using Metanui.Reactive;
using Metanui.Ui.Regions;

namespace Metanui.Ui;

/// <summary>Mounts a root <see cref="Widget" /> into a platform container under a reactive root.</summary>
public sealed class WidgetApp(Action disposeRoot) : IDisposable
{
    public static IDisposable Mount(Widget root, object container, IWidgetRenderer renderer) =>
        Reactivity.Root<IDisposable>(disposeRoot =>
        {
            var app = new WidgetApp(disposeRoot);
            var topLevel = new Fragment(renderer, container, null);

            Reactivity.OnCleanup(topLevel.Remove);

            try
            {
                root.Mount(new MountContext(renderer, container, null, topLevel));
            }
            catch
            {
                DisposeAfterFailedMount(app);

                throw;
            }

            return app;
        });

    public void Dispose() => disposeRoot();

    private static void DisposeAfterFailedMount(WidgetApp app)
    {
        try
        {
            app.Dispose();
        }
        catch (Exception)
        {
            // Keep the original mount failure.
        }
    }
}
