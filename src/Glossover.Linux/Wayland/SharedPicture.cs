using System.ComponentModel;
using System.Runtime.InteropServices;
using Glossover.Core.Imaging;

namespace Glossover.Linux.Wayland;

/// <summary>Memory into which the compositor draws a picture.</summary>
internal sealed unsafe partial class SharedPicture : IDisposable
{
    // Formats with four bytes for each pixel. The names give the order of the bytes in memory.
    private const uint Bgra = 0;
    private const uint Bgrx = 1;
    private const uint Rgba = 0x34324241;
    private const uint Rgbx = 0x34324258;

    private readonly WaylandConnection _connection;
    private readonly uint _format;
    private readonly byte* _pixels;

    public SharedPicture(WaylandConnection connection, uint sharedMemory, int width, int height, uint format)
    {
        _connection = connection;
        _format = format;
        (Width, Height) = (width, height);

        var stride = width * ImageFrame.BytesPerPixel;
        var file = CreateMemoryFile("glossover", 1);
        if (file < 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
        try
        {
            const int canReadAndWrite = 3, isShared = 1;
            if (SetSize(file, Size) != 0) throw new Win32Exception(Marshal.GetLastPInvokeError());
            _pixels = Map(0, Size, canReadAndWrite, isShared, file, 0);
            if (_pixels == (byte*)-1) throw new Win32Exception(Marshal.GetLastPInvokeError());

            var pool = connection.Create(sharedMemory, 0, null, [(uint)Size], file);
            Buffer = connection.Create(pool, 0, null, [0, (uint)width, (uint)height, (uint)stride, format]);
            connection.Send(pool, 1);
        }
        finally
        {
            _ = Close(file);
        }
    }

    public uint Buffer { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>How the compositor has turned the picture, like the monitor that shows it.</summary>
    public uint Transform { get; set; }

    /// <summary>Size of the picture after it is turned back.</summary>
    public (int Width, int Height) TurnedSize => Transform % 2 == 0 ? (Width, Height) : (Height, Width);

    private nint Size => (nint)Width * Height * ImageFrame.BytesPerPixel;

    /// <summary>Returns the best format that <see cref="CopyTo"/> can read, or null.</summary>
    public static uint? ChooseFormat(IReadOnlyCollection<uint> offered) =>
        new uint[] { Bgrx, Bgra, Rgbx, Rgba }.Where(offered.Contains).Select(format => (uint?)format).FirstOrDefault();

    /// <summary>Copies a part of the picture, turned back to how the user sees it. Rows above it become black.</summary>
    public void CopyTo(ImageFrame target, int left, int top)
    {
        var pixels = MemoryMarshal.Cast<byte, uint>(target.Pixels.AsSpan());
        var rowLength = target.Stride / ImageFrame.BytesPerPixel;
        var source = new ReadOnlySpan<uint>(_pixels, Width * Height);
        for (var y = 0; y < target.Height; y++)
        {
            var row = pixels.Slice(y * rowLength, target.Width);
            if (top + y < 0)
            {
                row.Clear();
                continue;
            }

            var start = IndexOf(left, top + y);
            var step = IndexOf(left + 1, top + y) - start;
            if (step == 1) source.Slice(start, row.Length).CopyTo(row);
            else
            {
                for (var x = 0; x < row.Length; x++) row[x] = source[start + x * step];
            }

            if (_format is Rgba or Rgbx) SwapRedAndBlue(row);
        }
    }

    public void Dispose()
    {
        _connection.Send(Buffer, 0);
        _connection.Forget(Buffer);
        _ = Unmap(_pixels, Size);
    }

    // Turned by 90 degrees to the left up to three times, and mirrored first if the value is 4 or more
    private int IndexOf(int x, int y)
    {
        var (width, height) = TurnedSize;
        if (Transform >= 4) x = width - 1 - x;
        var (column, line) = (Transform % 4) switch
        {
            1 => (y, width - 1 - x),
            2 => (width - 1 - x, height - 1 - y),
            3 => (height - 1 - y, x),
            _ => (x, y),
        };
        return line * Width + column;
    }

    private static void SwapRedAndBlue(Span<uint> pixels)
    {
        var i = 0;
        var middle = new System.Numerics.Vector<uint>(0xff00ff00);
        var low = new System.Numerics.Vector<uint>(0xff);
        for (var vectors = MemoryMarshal.Cast<uint, System.Numerics.Vector<uint>>(pixels); i < vectors.Length; i++)
        {
            var value = vectors[i];
            vectors[i] = (value & middle) | ((value >> 16) & low) | ((value & low) << 16);
        }

        for (i *= System.Numerics.Vector<uint>.Count; i < pixels.Length; i++)
        {
            var value = pixels[i];
            pixels[i] = (value & 0xff00ff00) | ((value >> 16) & 0xff) | ((value & 0xff) << 16);
        }
    }

    [LibraryImport("libc", EntryPoint = "memfd_create", SetLastError = true, StringMarshalling = StringMarshalling.Utf8)]
    private static partial int CreateMemoryFile(string name, uint flags);

    [LibraryImport("libc", EntryPoint = "ftruncate", SetLastError = true)]
    private static partial int SetSize(int file, nint size);

    [LibraryImport("libc", EntryPoint = "mmap", SetLastError = true)]
    private static partial byte* Map(nint address, nint size, int access, int flags, int file, nint offset);

    [LibraryImport("libc", EntryPoint = "munmap")]
    private static partial int Unmap(byte* address, nint size);

    [LibraryImport("libc", EntryPoint = "close")]
    private static partial int Close(int file);
}
