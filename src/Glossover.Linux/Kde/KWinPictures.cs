using System.Runtime.InteropServices;
using Glossover.Core.Imaging;
using Microsoft.Win32.SafeHandles;
using Tmds.DBus.Protocol;

namespace Glossover.Linux.Kde;

/// <summary>Pictures from KWin. It sends the pixels through a pipe, so nothing is written to the disk.</summary>
internal sealed partial class KWinPictures : IDisposable
{
    private const string Service = "org.kde.KWin";
    private const string Interface = "org.kde.KWin.ScreenShot2";
    private static readonly TimeSpan AnswerTime = TimeSpan.FromSeconds(3);

    private readonly DBusConnection _bus;

    private KWinPictures(DBusConnection bus) => _bus = bus;

    /// <summary>Returns null when D-Bus does not work.</summary>
    public static KWinPictures? TryOpen()
    {
        if (DBusAddress.Session is not { } address) return null;
        var bus = new DBusConnection(address);
        try
        {
            bus.ConnectAsync().AsTask().Wait(AnswerTime);
            return new KWinPictures(bus);
        }
        catch (AggregateException)
        {
            bus.Dispose();
            return null;
        }
    }

    public ImageFrame? TakeMonitor(string name) => Take("CaptureScreen", name);

    /// <summary>Without anything that lies over the window, and without its shadow.</summary>
    public ImageFrame? TakeWindow(string id) => Take("CaptureWindow", id);

    public void Dispose() => _bus.Dispose();

    private ImageFrame? Take(string method, string name)
    {
        try
        {
            return TakeAsync(method, name).WaitAsync(AnswerTime).GetAwaiter().GetResult();
        }
        catch (Exception e) when (e is DBusErrorReplyException or DBusConnectionException or TimeoutException or IOException)
        {
            return null;
        }
    }

    private async Task<ImageFrame?> TakeAsync(string method, string name)
    {
        // Numbers of the formats in Qt
        const uint redFirst = 16, redFirstPremultiplied = 18;

        // KWin has a copy of the end for writing, so this one has to be closed to see the end of the data
        var (reading, writing) = OpenPipe();
        using var pixels = new FileStream(reading, FileAccess.Read, bufferSize: 0);
        Task<Dictionary<string, VariantValue>> answer;
        using (writing) answer = _bus.CallMethodAsync(Request(method, name, writing), static (message, _) =>
            message.GetBodyReader().ReadDictionaryOfStringToVariantValue());
        var about = await answer.ConfigureAwait(false);

        int width = (int)about["width"].GetUInt32(), height = (int)about["height"].GetUInt32();
        var stride = (int)about["stride"].GetUInt32();
        var data = new byte[stride * height];
        await pixels.ReadExactlyAsync(data).ConfigureAwait(false);
        if (about["format"].GetUInt32() is >= redFirst and <= redFirstPremultiplied) SwapRedAndBlue(data);
        return new ImageFrame(data, width, height, stride);
    }

    private static void SwapRedAndBlue(byte[] pixels)
    {
        foreach (ref var pixel in MemoryMarshal.Cast<byte, uint>(pixels.AsSpan()))
            pixel = pixel & 0xff00ff00 | (pixel & 0xff) << 16 | pixel >> 16 & 0xff;
    }

    private MessageBuffer Request(string method, string name, SafeFileHandle pipe)
    {
        using var writer = _bus.GetMessageWriter();
        writer.WriteMethodCallHeader(Service, "/org/kde/KWin/ScreenShot2", Interface, method, "sa{sv}h");
        writer.WriteString(name);
        writer.WriteDictionary(new Dictionary<string, VariantValue>
        {
            ["include-decoration"] = true,
            ["include-shadow"] = false,
            ["include-cursor"] = false,
            ["native-resolution"] = true,
        });
        writer.WriteHandle(pipe);
        return writer.CreateMessage();
    }

    private static (SafeFileHandle Reading, SafeFileHandle Writing) OpenPipe()
    {
        const int closeOnExec = 0x80000;
        Span<int> ends = stackalloc int[2];
        if (OpenPipe(ends, closeOnExec) != 0) throw new IOException(Marshal.GetLastPInvokeErrorMessage());
        return (new SafeFileHandle(ends[0], ownsHandle: true), new SafeFileHandle(ends[1], ownsHandle: true));
    }

    [LibraryImport("libc", EntryPoint = "pipe2", SetLastError = true)]
    private static partial int OpenPipe(Span<int> ends, int flags);
}
