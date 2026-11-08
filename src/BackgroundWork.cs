using System.Runtime.ExceptionServices;

namespace VL.TextInterpolation;

/// <summary>
/// One piece of work at a time, on a worker thread, for an (Async) node. <see cref="Start"/> runs
/// it, dropping whatever was still running (that result is never handed over); <see cref="Poll"/>,
/// called every frame, hands the result over once it is ready. The last result stays until the
/// next one replaces it. A failure is rethrown by every <see cref="Poll"/> until the next
/// <see cref="Start"/>, so the node shows the error the way the synchronous node would.
/// </summary>
internal sealed class BackgroundWork<T> : IDisposable where T : class
{
    private Task<T>? _running;
    private CancellationTokenSource? _cancellation;
    private ExceptionDispatchInfo? _failure;

    /// <summary>The last finished result; null until the first run finishes.</summary>
    public T? Result { get; private set; }

    /// <summary>Whether a run is under way.</summary>
    public bool InProgress => _running is not null;

    /// <summary>Runs <paramref name="work"/> in the background, dropping the run before it.</summary>
    public void Start(Func<CancellationToken, T> work)
    {
        _cancellation?.Cancel();
        _cancellation = new CancellationTokenSource();
        _failure = null;
        var cancellation = _cancellation.Token;
        _running = Task.Run(() => work(cancellation), cancellation);
    }

    /// <summary>Takes over a finished run: true on the one call that hands over a new result.</summary>
    public bool Poll()
    {
        if (_running is { IsCompleted: true } finished)
        {
            _running = null;
            if (finished.IsCompletedSuccessfully)
            {
                Result = finished.Result;
                return true;
            }
            if (finished.IsFaulted)
                _failure = ExceptionDispatchInfo.Capture(finished.Exception!.GetBaseException());
        }
        _failure?.Throw();
        return false;
    }

    /// <summary>Drops the run under way and any failure, and waits: the last result stays.</summary>
    public void Clear()
    {
        _cancellation?.Cancel();
        _running = null;
        _failure = null;
    }

    /// <summary>Asks the run under way to stop; <see cref="Poll"/> still hands over what it returns.</summary>
    public void Cancel() => _cancellation?.Cancel();

    public void Dispose() => _cancellation?.Cancel();
}
