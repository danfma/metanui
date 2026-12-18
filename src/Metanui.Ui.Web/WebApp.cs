using Metanui.Reactive;
using Metanui.Ui.Web.Dom;

namespace Metanui.Ui.Web;

/// <summary>Web entry point mounting a widget tree into a DOM container with microtask scheduling.</summary>
public static class WebApp
{
    public static IDisposable Mount(Widget root, HTMLElement container)
    {
        EnsureMicrotaskScheduler();

        return WidgetApp.Mount(root, container, new DomWidgetRenderer());
    }

    /// <summary>
    /// Installs a <see cref="MicrotaskScheduler" /> when the reactive core still runs on its default
    /// <see cref="ManualFlushScheduler" />, so writes flush on the next microtask.
    /// </summary>
    public static void EnsureMicrotaskScheduler()
    {
        if (Reactivity.Scheduler is ManualFlushScheduler)
        {
            Reactivity.UseScheduler(new MicrotaskScheduler());
        }
    }
}
