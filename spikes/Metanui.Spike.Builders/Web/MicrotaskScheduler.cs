using Metanui.Reactive;
using Metanui.Spike.Builders.Web.Dom;

namespace Metanui.Spike.Builders.Web;

/// <summary>Flushes reactive writes on the next browser microtask.</summary>
public sealed class MicrotaskScheduler : IFlushScheduler
{
    public void Schedule(Action flush) => Browser.QueueMicrotask(flush);
}
