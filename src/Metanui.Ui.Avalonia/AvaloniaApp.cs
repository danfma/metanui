using Avalonia.Controls;
using Metanui.Reactive;

namespace Metanui.Ui.Avalonia;

/// <summary>Entry point mounting a <see cref="Widget" /> tree into an Avalonia container.</summary>
public static class AvaloniaApp
{
    public static IDisposable Mount(Widget root, Panel container)
    {
        EnsureDispatcherScheduler();

        return WidgetApp.Mount(root, container, new AvaloniaWidgetRenderer());
    }

    public static IDisposable Mount(Widget root, ContentControl host)
    {
        EnsureDispatcherScheduler();

        var container = new Panel();

        host.Content = container;

        var mounted = WidgetApp.Mount(root, container, new AvaloniaWidgetRenderer());

        return new ContentMountHandle(host, container, mounted);
    }

    /// <summary>
    /// Installs an <see cref="AvaloniaDispatcherScheduler" /> when the reactive core still uses its
    /// default <see cref="ManualFlushScheduler" />.
    /// </summary>
    public static void EnsureDispatcherScheduler()
    {
        if (Reactivity.Scheduler is ManualFlushScheduler)
        {
            Reactivity.UseScheduler(new AvaloniaDispatcherScheduler());
        }
    }

    private sealed class ContentMountHandle(
        ContentControl host,
        Panel container,
        IDisposable mounted
    ) : IDisposable
    {
        public void Dispose()
        {
            mounted.Dispose();

            if (ReferenceEquals(host.Content, container))
            {
                host.Content = null;
            }
        }
    }
}
