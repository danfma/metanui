using Metanui.Reactive;
using Metanui.Spike.Builders.Core;
using Metanui.Spike.Builders.Web.Dom;

namespace Metanui.Spike.Builders.Web;

/// <summary>Web entry point mounting a widget tree into a DOM container with microtask scheduling.</summary>
public static class WebApp
{
    public static IDisposable Mount(Widget root, HTMLElement container)
    {
        if (Reactivity.Scheduler is ManualFlushScheduler)
        {
            Reactivity.UseScheduler(new MicrotaskScheduler());
        }

        return WidgetApp.Mount(root, container, new DomWidgetRenderer());
    }
}
