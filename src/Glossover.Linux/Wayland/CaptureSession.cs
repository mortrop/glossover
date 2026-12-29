using Glossover.Core.Imaging;

namespace Glossover.Linux.Wayland;

/// <summary>
/// Takes pictures of one monitor or window. After the first one the compositor waits with the next
/// until something changes, so a still picture costs nothing.
/// </summary>
internal sealed class CaptureSession : IDisposable
{
    private static readonly TimeSpan FirstPicture = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan NextPicture = TimeSpan.FromMilliseconds(30);

    private readonly WaylandConnection _connection;
    private readonly uint _sharedMemory;
    private readonly uint _source;
    private readonly uint _session;
    private readonly AutoResetEvent _progress = new(false);
    private readonly List<uint> _formats = [];

    // Described by the compositor before the first picture and after every change of the size
    private (int Width, int Height) _size;
    private bool _isDescribed;
    private volatile bool _isStopped;

    // The compositor draws in one while the other can be read
    private SharedPicture? _shown;
    private SharedPicture? _drawn;
    private uint _frame;
    private volatile FrameState _state;
    private uint _transform;

    /// <param name="connection">The connection.</param>
    /// <param name="sharedMemory">The service for shared memory.</param>
    /// <param name="manager">The service that copies pictures.</param>
    /// <param name="source">What to capture. It is released together with the session.</param>
    public CaptureSession(WaylandConnection connection, uint sharedMemory, uint manager, uint source)
    {
        _connection = connection;
        _sharedMemory = sharedMemory;
        _source = source;
        _session = connection.Create(manager, 0, OnSessionEvent, [source, 0]);
    }

    private enum FrameState
    {
        None,
        Waiting,
        Ready,
        Failed,
    }

    /// <summary>Size of the last picture.</summary>
    public (int Width, int Height) Size => _shown?.TurnedSize ?? default;

    /// <summary>Gets a new picture if there is one. Returns false when nothing can be captured.</summary>
    public bool Update()
    {
        // The second try comes after the window has changed its size
        for (var i = 0; i < 2; i++)
        {
            if (_isStopped || _connection.IsClosed) return false;
            if (_state == FrameState.None && !Request()) return false;
            var end = DateTime.UtcNow + (_shown is null ? FirstPicture : NextPicture);
            while (_state == FrameState.Waiting && !_isStopped && end - DateTime.UtcNow is var left && left > TimeSpan.Zero)
                _progress.WaitOne(left);

            if (_state == FrameState.Waiting) return _shown is not null;
            var isReady = _state == FrameState.Ready;
            ForgetFrame();
            if (!isReady) continue;

            _drawn!.Transform = _transform;
            (_shown, _drawn) = (_drawn, _shown);
            return true;
        }

        return false;
    }

    /// <summary>Copies a part of the last picture.</summary>
    /// <param name="area">Has to lie inside. Only negative rows are allowed, and they stay black.</param>
    /// <param name="reuse">An old frame that may be overwritten if it has the same size.</param>
    public ImageFrame Copy(PixelRect area, ImageFrame? reuse)
    {
        var stride = area.Width * ImageFrame.BytesPerPixel;
        var frame = reuse is not null && (reuse.Width, reuse.Height) == (area.Width, area.Height)
            ? reuse
            : new ImageFrame(new byte[stride * area.Height], area.Width, area.Height, stride);
        _shown!.CopyTo(frame, area.X, area.Y);
        return frame;
    }

    public void Dispose()
    {
        ForgetFrame();
        _connection.Send(_session, 1);
        _connection.Forget(_session);
        _connection.Send(_source, 0);
        _connection.Forget(_source);
        _shown?.Dispose();
        _drawn?.Dispose();
    }

    private bool Request()
    {
        var end = DateTime.UtcNow + FirstPicture;
        while (!Volatile.Read(ref _isDescribed) && !_isStopped && end - DateTime.UtcNow is var left && left > TimeSpan.Zero)
            _progress.WaitOne(left);

        uint? format;
        (int Width, int Height) size;
        lock (_formats) (format, size) = (SharedPicture.ChooseFormat(_formats), _size);
        if (format is null || size.Width <= 0 || size.Height <= 0) return false;

        if (_drawn is null || (_drawn.Width, _drawn.Height) != size)
        {
            _drawn?.Dispose();
            _drawn = new SharedPicture(_connection, _sharedMemory, size.Width, size.Height, format.Value);
        }

        _state = FrameState.Waiting;
        _transform = 0;
        _frame = _connection.Create(_session, 0, OnFrameEvent);
        _connection.Send(_frame, 1, _drawn.Buffer);
        _connection.Send(_frame, 2, 0, 0, (uint)size.Width, (uint)size.Height);
        _connection.Send(_frame, 3);
        return true;
    }

    private void ForgetFrame()
    {
        if (_state == FrameState.None) return;
        _connection.Send(_frame, 0);
        _connection.Forget(_frame);
        _state = FrameState.None;
    }

    private void OnSessionEvent(int code, WaylandArguments arguments)
    {
        const int size = 0, format = 1, done = 4, stopped = 5;
        lock (_formats)
        {
            switch (code)
            {
                case size:
                    // Everything is described again
                    _formats.Clear();
                    _size = (arguments.ReadInt(), arguments.ReadInt());
                    return;
                case format: _formats.Add(arguments.ReadUInt()); return;
                case done: Volatile.Write(ref _isDescribed, true); break;
                case stopped: _isStopped = true; break;
                default: return;
            }
        }

        _progress.Set();
    }

    private void OnFrameEvent(int code, WaylandArguments arguments)
    {
        const int transform = 0, ready = 3, failed = 4;
        if (code == transform) _transform = arguments.ReadUInt();
        if (code is not (ready or failed)) return;
        _state = code == ready ? FrameState.Ready : FrameState.Failed;
        _progress.Set();
    }
}
