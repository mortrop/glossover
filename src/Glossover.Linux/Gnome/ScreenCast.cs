using System.Diagnostics;
using Glossover.Core.Imaging;
using Microsoft.Win32.SafeHandles;
using Tmds.DBus.Protocol;

namespace Glossover.Linux.Gnome;

/// <param name="Place">The place of the monitor, in units of the compositor.</param>
/// <param name="Picture">Everything on it.</param>
internal sealed record SharedMonitor(PixelRect Place, ImageFrame Picture);

/// <summary>
/// Pictures of the screen through the portal for sharing it. The desktop asks the user once, and
/// then the app may do it again with a code from the desktop. Sharing lasts only as long as it
/// takes to get one picture, so the app cannot watch the screen all the time.
/// </summary>
internal sealed class ScreenCast(DBusConnection bus)
{
    private const string Service = "org.freedesktop.portal.Desktop";
    private const string PortalPath = "/org/freedesktop/portal/desktop";
    private const string Interface = "org.freedesktop.portal.ScreenCast";

    private static readonly TimeSpan PictureTime = TimeSpan.FromSeconds(3);

    // The user has to read the question of the desktop
    private static readonly TimeSpan QuestionTime = TimeSpan.FromMinutes(2);

    // An answer that takes longer has come from the user, and the window with the question fades out after it
    private static readonly TimeSpan SilentTime = TimeSpan.FromSeconds(0.7);
    private static readonly TimeSpan FadeTime = TimeSpan.FromSeconds(0.5);

    private readonly string _codePath = Path.Combine(UserFolders.Data, "Glossover", "screen-permission");
    private int _requestCount;

    private delegate void WriteArguments(ref MessageWriter writer);

    /// <summary>Whether the user has already agreed.</summary>
    public bool IsAllowed => File.Exists(_codePath);

    /// <summary>Takes a picture of every monitor that the user shares. There are none when the user does not agree.</summary>
    /// <param name="monitorCount">How many monitors there are. The user is asked again when there are more than before.</param>
    public async Task<IReadOnlyList<SharedMonitor>> TakeAsync(int monitorCount)
    {
        string? session = null;
        try
        {
            var created = await AskAsync("CreateSession", "a{sv}", SessionBus.AnswerTime, (ref MessageWriter _) => { }, new()
            {
                ["session_handle_token"] = $"glossover{Environment.ProcessId}",
            }).ConfigureAwait(false);
            session = created?["session_handle"].GetString();
            if (session is null) return [];
            void WriteSession(ref MessageWriter writer) => writer.WriteObjectPath(session);

            const uint monitors = 1, withoutCursor = 1, untilRevoked = 2;
            var options = new Dictionary<string, VariantValue>
            {
                ["types"] = monitors,
                ["multiple"] = true,
                ["cursor_mode"] = withoutCursor,
                ["persist_mode"] = untilRevoked,
            };
            var (allowedCount, savedCode) = ReadCode();
            if (allowedCount >= monitorCount) options["restore_token"] = savedCode;
            if (await AskAsync("SelectSources", "oa{sv}", SessionBus.AnswerTime, WriteSession, options).ConfigureAwait(false) is null) return [];

            var start = Stopwatch.GetTimestamp();
            var answer = await AskAsync("Start", "osa{sv}", QuestionTime, (ref MessageWriter writer) =>
            {
                WriteSession(ref writer);
                writer.WriteString("");
            }, []).ConfigureAwait(false);
            if (answer is null) return [];
            if (Stopwatch.GetElapsedTime(start) > SilentTime)
            {
                allowedCount = monitorCount;
                await Task.Delay(FadeTime).ConfigureAwait(false);
            }

            // Every code works only once
            if (answer.TryGetValue("restore_token", out var code)) SaveCode(allowedCount, code.GetString());
            return await TakeAsync(session, answer["streams"]).ConfigureAwait(false);
        }
        catch (Exception e) when (SessionBus.IsProblem(e) || e is UnauthorizedAccessException)
        {
            return [];
        }
        finally
        {
            if (session is not null) Close(session);
        }
    }

    private async Task<IReadOnlyList<SharedMonitor>> TakeAsync(string session, VariantValue streams)
    {
        var videos = new List<uint>();
        var places = new List<PixelRect>();
        for (var i = 0; i < streams.Count; i++)
        {
            var details = streams.GetItem(i).GetItem(1).GetDictionary<string, VariantValue>();
            if (!details.TryGetValue("position", out var position) || !details.TryGetValue("size", out var size)) continue;
            videos.Add(streams.GetItem(i).GetItem(0).GetUInt32());
            places.Add(new PixelRect(
                position.GetItem(0).GetInt32(), position.GetItem(1).GetInt32(), size.GetItem(0).GetInt32(), size.GetItem(1).GetInt32()));
        }

        using var connection = await bus.CallMethodAsync(
            Request("OpenPipeWireRemote", "oa{sv}", (ref MessageWriter writer) =>
            {
                writer.WriteObjectPath(session);
                writer.WriteDictionary(new Dictionary<string, VariantValue>());
            }),
            static (message, _) => message.GetBodyReader().ReadHandle<SafeFileHandle>()).WaitAsync(SessionBus.AnswerTime).ConfigureAwait(false);
        if (connection is null) return [];
        var pictures = await Task.Run(() => VideoFrames.TakeFirst(connection, videos, PictureTime)).ConfigureAwait(false);
        return [.. places.Zip(pictures).Where(pair => pair.Second is not null).Select(pair => new SharedMonitor(pair.First, pair.Second!))];
    }

    /// <summary>The portal answers with a signal, because it may have to ask the user first.</summary>
    /// <returns>Null when the user or the desktop does not agree.</returns>
    private async Task<Dictionary<string, VariantValue>?> AskAsync(
        string method, string types, TimeSpan time, WriteArguments write, Dictionary<string, VariantValue> options)
    {
        const uint agreed = 0;
        var token = $"glossover{Interlocked.Increment(ref _requestCount)}";
        var sender = bus.UniqueName!.TrimStart(':').Replace('.', '_');
        var answer = new TaskCompletionSource<(uint Result, Dictionary<string, VariantValue> Details)>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        using var signal = await bus.WatchSignalAsync(
            Service, $"{PortalPath}/request/{sender}/{token}", "org.freedesktop.portal.Request", "Response",
            static (message, _) =>
            {
                var reader = message.GetBodyReader();
                return (reader.ReadUInt32(), reader.ReadDictionaryOfStringToVariantValue());
            },
            notification =>
            {
                if (notification.HasValue) answer.TrySetResult(notification.Value);
                else answer.TrySetException(notification.Exception);
            },
            ObserverFlags.EmitOnConnectionClosed).ConfigureAwait(false);

        options["handle_token"] = token;
        await bus.CallMethodAsync(Request(method, types, (ref MessageWriter writer) =>
        {
            write(ref writer);
            writer.WriteDictionary(options);
        })).WaitAsync(SessionBus.AnswerTime).ConfigureAwait(false);
        var (result, details) = await answer.Task.WaitAsync(time).ConfigureAwait(false);
        return result == agreed ? details : null;
    }

    // The first line has the number of monitors that there were when the user agreed
    private (int MonitorCount, string Code) ReadCode() =>
        IsAllowed && File.ReadAllLines(_codePath) is [var count, var code] && int.TryParse(count, out var monitorCount)
            ? (monitorCount, code)
            : (0, "");

    private void SaveCode(int monitorCount, string code)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_codePath)!);
        File.WriteAllText(_codePath, $"{monitorCount}\n{code}\n");
    }

    // There is nothing to do when it does not work, so nobody waits for the answer
    private void Close(string session)
    {
        using var writer = bus.GetMessageWriter();
        writer.WriteMethodCallHeader(Service, session, "org.freedesktop.portal.Session", "Close", flags: MessageFlags.NoReplyExpected);
        bus.TrySendMessage(writer.CreateMessage());
    }

    private MessageBuffer Request(string method, string types, WriteArguments write)
    {
        var writer = bus.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, PortalPath, Interface, method, types);
            write(ref writer);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
