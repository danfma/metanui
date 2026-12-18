using Avalonia.Threading;
using Metanui.Reactive;

namespace Metanui.Ui.Avalonia;

/// <summary>Avalonia flush scheduler posting reactive updates onto <see cref="Dispatcher.UIThread" />.</summary>
public sealed class AvaloniaDispatcherScheduler : IFlushScheduler
{
    public void Schedule(Action flush) =>
        Dispatcher.UIThread.Post(flush, DispatcherPriority.Normal);
}
