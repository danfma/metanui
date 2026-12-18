using Avalonia.Headless;
using Metanui.Reactive;

namespace Metanui.Ui.Avalonia.Tests;

internal static class HeadlessSession
{
    private static readonly Lazy<HeadlessUnitTestSession> Session = new(() =>
        HeadlessUnitTestSession.StartNew(typeof(TestApp))
    );

    internal static void Run(Action body)
    {
        Session
            .Value.Dispatch(
                () =>
                {
                    try
                    {
                        Reactivity.UseScheduler(new ManualFlushScheduler());
                        body();
                    }
                    finally
                    {
                        Reactivity.UseScheduler(new ManualFlushScheduler());
                        Reactivity.Flush();
                    }
                },
                CancellationToken.None
            )
            .GetAwaiter()
            .GetResult();
    }
}
