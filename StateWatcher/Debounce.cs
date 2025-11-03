using System;
using System.Threading;
using System.Threading.Tasks;

namespace StateWatcher;

public static class Debounce
{
    public static Action Action(TimeSpan delay, Action action)
    {
        CancellationTokenSource? cts = null;
        return () =>
        {
            cts?.Cancel();
            var local = new CancellationTokenSource();
            cts = local;
            _ = Task.Delay(delay, local.Token).ContinueWith(t =>
            {
                if (!t.IsCanceled) action();
            });
        };
    }
}
