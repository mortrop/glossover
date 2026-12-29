using System.Text;
using Glossover.Core.Input;
using Glossover.Linux.Shortcuts;
using Tmds.DBus.Protocol;

namespace Glossover.Linux.Kde;

/// <summary>
/// Shortcuts of KDE Plasma. A file describes the actions of the app, and the service of shortcuts
/// is told which keys start them. They are in the system settings under Keyboard → Shortcuts.
/// </summary>
internal sealed class PlasmaShortcuts : IDesktopShortcuts
{
    private const string Service = "org.kde.kglobalaccel";

    private static string FilePath => Path.Combine(UserFolders.Data, "kglobalaccel", DesktopEntry.FileName);

    public bool IsOptional => true;

    public bool AreAdded => File.Exists(FilePath);

    public bool IsTaken(HotkeyModifiers modifiers, HotkeyKey key)
    {
        try
        {
            using var bus = SessionBus.TryOpen();
            return bus is not null && OwnersOf(bus, KeyNames.ToQt(modifiers, key)).Any(owner => owner != DesktopEntry.FileName);
        }
        catch (Exception e) when (SessionBus.IsProblem(e))
        {
            return false;
        }
    }

    public bool Set(IReadOnlyCollection<DesktopShortcut> shortcuts)
    {
        try
        {
            using var bus = SessionBus.TryOpen();
            if (bus is null) return false;

            // Also the keys that the new shortcuts do not have
            foreach (var command in AppCommand.All) Call(bus, "unregister", "ss", (ref MessageWriter writer) =>
            {
                writer.WriteString(DesktopEntry.FileName);
                writer.WriteString(command);
            });

            if (shortcuts.Count == 0)
            {
                DesktopEntry.Delete(FilePath);
                return true;
            }

            DesktopEntry.Write(FilePath, Describe(shortcuts));
            foreach (var shortcut in shortcuts)
            {
                string[] action = [DesktopEntry.FileName, shortcut.Command, "Glossover", shortcut.Name];
                Call(bus, "doRegister", "as", (ref MessageWriter writer) => writer.WriteArray(action));
                Call(bus, "setShortcutKeys", "asa(ai)u", (ref MessageWriter writer) =>
                {
                    const uint present = 2, evenIfKnown = 4;
                    writer.WriteArray(action);
                    var keys = writer.WriteArrayStart(DBusType.Struct);
                    WriteKeys(ref writer, KeyNames.ToQt(shortcut.Modifiers, shortcut.Key));
                    writer.WriteArrayEnd(keys);
                    writer.WriteUInt32(present | evenIfKnown);
                });
            }

            return true;
        }
        catch (Exception e) when (SessionBus.IsProblem(e) || e is UnauthorizedAccessException)
        {
            return false;
        }
    }

    private delegate void WriteArguments(ref MessageWriter writer);

    private static string Describe(IReadOnlyCollection<DesktopShortcut> shortcuts)
    {
        var text = new StringBuilder(DesktopEntry.Describe(AppCommand.Panel, $"""
            Icon=glossover
            NoDisplay=true
            Actions={string.Concat(shortcuts.Select(shortcut => shortcut.Command + ";"))}

            """));
        foreach (var shortcut in shortcuts)
        {
            text.Append($"\n[Desktop Action {shortcut.Command}]\nName={shortcut.Name}\nExec={AppCommand.With(shortcut.Command)}\n");
        }

        return text.ToString();
    }

    private static List<string> OwnersOf(DBusConnection bus, int key) => bus.CallMethodAsync(
        Request(bus, "globalShortcutsByKey", "(ai)(i)", (ref MessageWriter writer) =>
        {
            const int sameKeys = 0;
            WriteKeys(ref writer, key);
            writer.WriteStructureStart();
            writer.WriteInt32(sameKeys);
        }),
        static (message, _) =>
        {
            var owners = new List<string>();
            var reader = message.GetBodyReader();
            var end = reader.ReadArrayStart(DBusType.Struct);
            while (reader.HasNext(end))
            {
                reader.AlignStruct();
                reader.ReadString();
                reader.ReadString();
                owners.Add(reader.ReadString());
                for (var i = 0; i < 3; i++) reader.ReadString();
                for (var i = 0; i < 2; i++) reader.ReadArrayOfInt32();
            }

            return owners;
        }).WaitAsync(SessionBus.AnswerTime).GetAwaiter().GetResult();

    // A sequence of up to four combinations. Only the first one is used.
    private static void WriteKeys(ref MessageWriter writer, int key)
    {
        writer.WriteStructureStart();
        writer.WriteArray(new[] { key, 0, 0, 0 });
    }

    private static void Call(DBusConnection bus, string method, string types, WriteArguments write) =>
        bus.CallMethodAsync(Request(bus, method, types, write)).WaitAsync(SessionBus.AnswerTime).GetAwaiter().GetResult();

    private static MessageBuffer Request(DBusConnection bus, string method, string types, WriteArguments write)
    {
        var writer = bus.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, "/kglobalaccel", "org.kde.KGlobalAccel", method, types);
            write(ref writer);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
