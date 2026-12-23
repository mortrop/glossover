using static Glossover.Windows.NativeMethods;

namespace Glossover.Windows;

/// <summary>Tells when the user switches to a window of another program.</summary>
public sealed class ForegroundWatcher : IDisposable
{
    private const uint ForegroundChanged = 3;
    private const uint SkipOwnProcess = 2;

    // Windows keeps only a pointer, so the delegate must stay alive
    private readonly WindowEvent _callback;
    private readonly nint _hook;

    /// <summary>Has to be created on a thread with a message loop, which then raises the event.</summary>
    public ForegroundWatcher()
    {
        _callback = (_, _, _, _, _, _, _) => Changed?.Invoke();
        _hook = SetWinEventHook(ForegroundChanged, ForegroundChanged, 0, _callback, 0, 0, SkipOwnProcess);
    }

    public event Action? Changed;

    public void Dispose() => UnhookWinEvent(_hook);
}
