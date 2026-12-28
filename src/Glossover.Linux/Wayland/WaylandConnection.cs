using System.Buffers.Binary;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;

namespace Glossover.Linux.Wayland;

/// <summary>Receives the events of one object.</summary>
internal delegate void WaylandEvent(int code, WaylandArguments arguments);

/// <summary>
/// Talks to the compositor directly. Only the few requests that the app needs are used, so this
/// is smaller than bindings of the whole library. Events are raised on a thread of its own.
/// </summary>
internal sealed unsafe partial class WaylandConnection : IDisposable
{
    private const uint Display = 1;
    private const int HeaderSize = 8;
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(3);

    private readonly Socket _socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
    private readonly Lock _sending = new();
    private readonly Dictionary<uint, WaylandEvent> _handlers = [];
    private readonly Queue<uint> _freeIds = new();
    private readonly Dictionary<string, List<(uint Name, uint Version)>> _globals = [];
    private readonly uint _registry;
    private uint _lastId = Display;

    private WaylandConnection(string path)
    {
        _socket.Connect(new UnixDomainSocketEndPoint(path));
        _handlers[Display] = OnDisplayEvent;
        _registry = Create(Display, 1, OnRegistryEvent);
        new Thread(Receive) { IsBackground = true, Name = "Wayland" }.Start();
        Synchronize();
    }

    /// <summary>The compositor has closed the connection.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Returns null when the desktop does not use Wayland.</summary>
    public static WaylandConnection? TryOpen()
    {
        var folder = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        var name = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
        if (string.IsNullOrEmpty(name) || folder is null) return null;
        try
        {
            return new WaylandConnection(Path.Combine(folder, name));
        }
        catch (Exception e) when (e is SocketException or TimeoutException)
        {
            return null;
        }
    }

    public bool Has(string type) => _globals.ContainsKey(type);

    /// <summary>Gets a service of the compositor, or 0 when it does not have it.</summary>
    public uint Bind(string type, uint version, WaylandEvent? handler = null) =>
        _globals.TryGetValue(type, out var found) ? Bind(type, found[0].Name, Math.Min(version, found[0].Version), handler) : 0;

    /// <summary>Gets all objects of a kind, for example monitors.</summary>
    public IReadOnlyList<uint> BindAll(string type, uint version, Func<WaylandEvent> handler) =>
        _globals.TryGetValue(type, out var found)
            ? found.ConvertAll(global => Bind(type, global.Name, Math.Min(version, global.Version), handler()))
            : [];

    /// <summary>Sends a request that creates an object, which is always its first argument.</summary>
    /// <param name="file">An open file to send together with the request.</param>
    public uint Create(uint target, int request, WaylandEvent? handler, ReadOnlySpan<uint> arguments = default, int file = -1)
    {
        // The compositor expects the numbers of new objects in order
        lock (_sending)
        {
            var id = NewObject(handler);
            Send(target, request, [id, .. arguments], file);
            return id;
        }
    }

    /// <summary>Listens to an object that the compositor has created.</summary>
    public void Listen(uint id, WaylandEvent handler)
    {
        lock (_handlers) _handlers[id] = handler;
    }

    public void Forget(uint id)
    {
        lock (_handlers) _handlers.Remove(id);
    }

    public void Send(uint target, int request, params ReadOnlySpan<uint> arguments) =>
        Send(target, request, arguments, file: -1);

    /// <summary>Waits until the compositor has answered everything sent before.</summary>
    /// <exception cref="TimeoutException">It does not answer.</exception>
    public void Synchronize()
    {
        using var done = new ManualResetEventSlim();
        Create(Display, 0, (_, _) => done.Set());
        if (!done.Wait(AnswerTime)) throw new TimeoutException();
    }

    public void Dispose()
    {
        IsClosed = true;
        _socket.Dispose();
    }

    private uint Bind(string type, uint name, uint version, WaylandEvent? handler)
    {
        var text = Encoding.UTF8.GetBytes(type + "\0");
        var arguments = new uint[4 + (text.Length + 3) / 4];
        arguments[0] = name;
        arguments[1] = (uint)text.Length;
        text.CopyTo(MemoryMarshal.AsBytes(arguments.AsSpan(2)));
        arguments[^2] = version;
        lock (_sending)
        {
            arguments[^1] = NewObject(handler);
            Send(_registry, 0, arguments);
        }

        return arguments[^1];
    }

    private uint NewObject(WaylandEvent? handler)
    {
        lock (_handlers)
        {
            var id = _freeIds.Count > 0 ? _freeIds.Dequeue() : ++_lastId;
            _handlers[id] = handler ?? ((_, _) => { });
            return id;
        }
    }

    private void Send(uint target, int request, ReadOnlySpan<uint> arguments, int file)
    {
        var values = MemoryMarshal.AsBytes(arguments);
        var message = new byte[HeaderSize + values.Length];
        MemoryMarshal.Write(message, target);
        MemoryMarshal.Write(message.AsSpan(4), (uint)(message.Length << 16 | request));
        values.CopyTo(message.AsSpan(HeaderSize));

        lock (_sending)
        {
            if (IsClosed) return;
            try
            {
                if (file < 0) _socket.Send(message);
                else SendWithFile(message, file);
            }
            catch (Exception e) when (e is SocketException or ObjectDisposedException)
            {
                IsClosed = true;
            }
        }
    }

    // .NET cannot send files through a socket
    private void SendWithFile(byte[] message, int file)
    {
        const int socketLevel = 1, rights = 1, controlSize = 24;
        var control = stackalloc byte[controlSize];
        *(nint*)control = 20;
        ((int*)control)[2] = socketLevel;
        ((int*)control)[3] = rights;
        ((int*)control)[4] = file;
        fixed (byte* data = message)
        {
            var part = new Part { Data = data, Length = message.Length };
            var header = new MessageHeader { Parts = &part, PartCount = 1, Control = control, ControlLength = controlSize };
            if (SendMessage((int)_socket.Handle, &header, 0) < 0) IsClosed = true;
        }
    }

    private void Receive()
    {
        var buffer = new byte[1 << 16];
        var length = 0;
        try
        {
            while (_socket.Receive(buffer.AsSpan(length)) is var count and > 0)
            {
                length += count;
                var start = 0;
                while (length - start >= HeaderSize)
                {
                    var target = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(start));
                    var code = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(start + 4));
                    var size = (int)(code >> 16);
                    if (length - start < size) break;

                    WaylandEvent? handler;
                    lock (_handlers) _handlers.TryGetValue(target, out handler);
                    handler?.Invoke(
                        (int)(code & 0xffff), new WaylandArguments(buffer.AsSpan(start + HeaderSize, size - HeaderSize)));
                    start += size;
                }

                buffer.AsSpan(start, length - start).CopyTo(buffer);
                length -= start;
            }
        }
        catch (Exception e) when (e is SocketException or ObjectDisposedException)
        {
        }

        IsClosed = true;
    }

    private void OnDisplayEvent(int code, WaylandArguments arguments)
    {
        // After an error, which would be a mistake in this app, the compositor closes the connection
        if (code != 1) return;
        lock (_handlers)
        {
            var id = arguments.ReadUInt();
            _handlers.Remove(id);
            _freeIds.Enqueue(id);
        }
    }

    private void OnRegistryEvent(int code, WaylandArguments arguments)
    {
        if (code != 0) return;
        var name = arguments.ReadUInt();
        var type = arguments.ReadText();
        if (!_globals.TryGetValue(type, out var found)) _globals[type] = found = [];
        found.Add((name, arguments.ReadUInt()));
    }

    [LibraryImport("libc", EntryPoint = "sendmsg", SetLastError = true)]
    private static partial nint SendMessage(int socket, MessageHeader* message, int flags);

    private struct Part
    {
        public byte* Data;
        public nint Length;
    }

    private struct MessageHeader
    {
        public nint Name;
        public uint NameLength;
        public Part* Parts;
        public nint PartCount;
        public byte* Control;
        public nint ControlLength;
        public int Flags;
    }
}
