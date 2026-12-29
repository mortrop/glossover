using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Glossover.Core.Imaging;
using Microsoft.Win32.SafeHandles;

namespace Glossover.Linux.Gnome;

/// <summary>
/// The first pictures of videos from PipeWire, the service through which Wayland desktops share
/// the screen.
/// </summary>
internal static unsafe partial class VideoFrames
{
    private static readonly Lazy<bool> Library = new(() =>
    {
        if (!NativeLibrary.TryLoad("libpipewire-0.3.so.0", out _)) return false;
        Initialize(0, 0);
        return true;
    });

    /// <summary>Whether the system has PipeWire.</summary>
    public static bool AreAvailable => Library.Value;

    /// <summary>Waits for one picture of every video.</summary>
    /// <param name="connection">An open connection to PipeWire. It is closed at the end.</param>
    /// <param name="videos">Their numbers in PipeWire.</param>
    /// <param name="time">How long to wait.</param>
    /// <returns>Null in place of the videos without a picture.</returns>
    public static ImageFrame?[] TakeFirst(SafeFileHandle connection, IReadOnlyList<uint> videos, TimeSpan time)
    {
        var loop = CreateLoop("glossover", 0);
        var context = CreateContext(GetLoop(loop), 0, 0);
        _ = StartLoop(loop);
        Lock(loop);

        // From now on PipeWire closes the connection
        var core = Connect(context, (int)connection.DangerousGetHandle(), 0, 0);
        connection.SetHandleAsInvalid();
        var streams = core == 0 ? [] : videos.Select(video => new Stream(core, video)).ToArray();
        Unlock(loop);

        var end = DateTime.UtcNow + time;
        foreach (var stream in streams)
        {
            var rest = end - DateTime.UtcNow;
            stream.HasEnded.Wait(rest > TimeSpan.Zero ? rest : TimeSpan.Zero);
        }

        Lock(loop);
        foreach (var stream in streams) stream.Dispose();
        if (core != 0) _ = Disconnect(core);
        DestroyContext(context);
        Unlock(loop);
        StopLoop(loop);
        DestroyLoop(loop);
        return [.. videos.Select((_, i) => streams.ElementAtOrDefault(i)?.Picture)];
    }

    /// <summary>One video. PipeWire calls it on a thread of its own.</summary>
    private sealed class Stream : IDisposable
    {
        private readonly GCHandle _self;
        private readonly nint _stream;
        private readonly void* _memory;
        private VideoFormat? _format;

        public Stream(nint core, uint video)
        {
            const int input = 0;
            const uint connectNow = 1, mapPictures = 4;
            _self = GCHandle.Alloc(this);

            // PipeWire keeps the addresses of both structures
            _memory = NativeMemory.AllocZeroed((nuint)(sizeof(Hook) + sizeof(Events)));
            var events = (Events*)((byte*)_memory + sizeof(Hook));
            events->Version = 2;
            events->StateChanged = &OnStateChanged;
            events->ParameterChanged = &OnParameterChanged;
            events->PictureReady = &OnPictureReady;

            _stream = CreateStream(core, "glossover", CreateProperties("media.type=Video media.category=Capture media.role=Screen"));
            AddListener(_stream, _memory, events, GCHandle.ToIntPtr(_self));
            fixed (byte* wanted = VideoFormat.DescribeWanted())
            {
                var parameters = stackalloc byte*[] { wanted };
                if (ConnectStream(_stream, input, video, connectNow | mapPictures, parameters, 1) < 0) HasEnded.Set();
            }
        }

        /// <summary>Set when there is a picture or there will not be any.</summary>
        public ManualResetEventSlim HasEnded { get; } = new();

        public ImageFrame? Picture { get; private set; }

        public void Dispose()
        {
            DestroyStream(_stream);
            NativeMemory.Free(_memory);
            _self.Free();
        }

        private static Stream From(nint data) => (Stream)GCHandle.FromIntPtr(data).Target!;

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnStateChanged(nint data, int oldState, int state, byte* error)
        {
            const int failed = -1;
            if (state == failed) From(data).HasEnded.Set();
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnParameterChanged(nint data, uint parameter, byte* value)
        {
            const uint format = 4;
            if (parameter != format || value is null) return;
            From(data)._format = VideoFormat.Read(new ReadOnlySpan<byte>(value, *(int*)value + 8));
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static void OnPictureReady(nint data)
        {
            var stream = From(data);
            while (TakeBuffer(stream._stream) is not null and var buffer)
            {
                if (stream.Picture is null && stream._format is { } format)
                {
                    stream.Picture = Read(buffer->Content, format);
                    if (stream.Picture is not null) stream.HasEnded.Set();
                }

                _ = ReturnBuffer(stream._stream, buffer);
            }
        }

        private static ImageFrame? Read(Content* content, VideoFormat format)
        {
            const int isBroken = 1;
            if (content->PartCount == 0) return null;
            var part = content->Parts;
            var place = part->Place;
            if (part->Pixels is null || place->Size == 0 || (place->Flags & isBroken) != 0) return null;

            var size = place->Stride * format.Height;
            if (place->Stride < format.Width * ImageFrame.BytesPerPixel || place->Offset + size > part->MaximumSize) return null;
            var pixels = new Span<byte>(part->Pixels + place->Offset, size).ToArray();
            if (format.IsRedFirst) PictureScaling.SwapRedAndBlue(pixels);
            return new ImageFrame(pixels, format.Width, format.Height, place->Stride);
        }
    }

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_init")]
    private static partial void Initialize(nint count, nint arguments);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_new", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint CreateLoop(string name, nint properties);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_get_loop")]
    private static partial nint GetLoop(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_start")]
    private static partial int StartLoop(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_stop")]
    private static partial void StopLoop(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_lock")]
    private static partial void Lock(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_unlock")]
    private static partial void Unlock(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_thread_loop_destroy")]
    private static partial void DestroyLoop(nint loop);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_context_new")]
    private static partial nint CreateContext(nint loop, nint properties, nuint dataSize);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_context_destroy")]
    private static partial void DestroyContext(nint context);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_context_connect_fd")]
    private static partial nint Connect(nint context, int connection, nint properties, nuint dataSize);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_core_disconnect")]
    private static partial int Disconnect(nint core);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_properties_new_string", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint CreateProperties(string properties);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_new", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint CreateStream(nint core, string name, nint properties);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_add_listener")]
    private static partial void AddListener(nint stream, void* hook, Events* events, nint data);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_connect")]
    private static partial int ConnectStream(nint stream, int direction, uint video, uint flags, byte** parameters, uint count);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_dequeue_buffer")]
    private static partial Buffer* TakeBuffer(nint stream);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_queue_buffer")]
    private static partial int ReturnBuffer(nint stream, Buffer* buffer);

    [LibraryImport("libpipewire-0.3.so.0", EntryPoint = "pw_stream_destroy")]
    private static partial void DestroyStream(nint stream);

    // The structures of PipeWire, up to the last field that is needed

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct Hook;

    [StructLayout(LayoutKind.Sequential)]
    private struct Events
    {
        public uint Version;
        public nint Destroyed;
        public delegate* unmanaged[Cdecl]<nint, int, int, byte*, void> StateChanged;
        public nint ControlChanged, AreaChanged;
        public delegate* unmanaged[Cdecl]<nint, uint, byte*, void> ParameterChanged;
        public nint BufferAdded, BufferRemoved;
        public delegate* unmanaged[Cdecl]<nint, void> PictureReady;
        public nint Drained, CommandReceived, TriggerDone;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Buffer
    {
        public Content* Content;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Content
    {
        public uint MetadataCount, PartCount;
        public nint Metadata;
        public Part* Parts;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Part
    {
        public uint Type, Flags;
        public nint File;
        public uint MapOffset, MaximumSize;
        public byte* Pixels;
        public Place* Place;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Place
    {
        public uint Offset, Size;
        public int Stride, Flags;
    }
}
