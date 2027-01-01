using System.Text.RegularExpressions;
using Glossover.Core.Input;
using Glossover.Linux.Shortcuts;

namespace Glossover.Linux.Gnome;

/// <summary>Shortcuts of GNOME. The user can see them in the settings under Keyboard → Custom Shortcuts.</summary>
internal sealed partial class GnomeShortcuts : IDesktopShortcuts
{
    private const string MediaKeys = "org.gnome.settings-daemon.plugins.media-keys";
    private const string ListName = "custom-keybindings";
    private const string PathStart = "/org/gnome/settings-daemon/plugins/media-keys/custom-keybindings/";
    private const string OwnPathStart = PathStart + "glossover-";

    private static readonly string[] Groups =
    [
        MediaKeys, "org.gnome.desktop.wm.keybindings", "org.gnome.shell.keybindings",
        "org.gnome.mutter.keybindings", "org.gnome.mutter.wayland.keybindings",
    ];

    public bool IsOptional => true;

    public bool AreAdded
    {
        get
        {
            using var settings = GnomeSettings.TryOpen(MediaKeys);
            return settings?.GetList(ListName).Any(IsOwn) == true;
        }
    }

    public bool IsTaken(HotkeyModifiers modifiers, HotkeyKey key)
    {
        using var settings = GnomeSettings.TryOpen(MediaKeys);
        if (settings is null) return false;
        var custom = settings.GetList(ListName).Where(path => !IsOwn(path)).Select(path =>
        {
            using var shortcut = OpenCustom(path);
            return shortcut?.GetText("binding") ?? "";
        });
        return custom.Concat(Groups.SelectMany(ReadAll)).Any(text => Contains(text, modifiers, key));
    }

    public bool Set(IReadOnlyCollection<DesktopShortcut> shortcuts)
    {
        using var settings = GnomeSettings.TryOpen(MediaKeys);
        if (settings is null) return false;

        // GNOME reads a shortcut when it appears in the list, so it has to be ready by then
        var isDone = true;
        foreach (var shortcut in shortcuts)
        {
            using var custom = OpenCustom(PathOf(shortcut.Command));
            isDone &= custom is not null
                && custom.SetText("name", $"Glossover: {shortcut.Name}")
                && custom.SetText("command", AppCommand.With(shortcut.Command))
                && custom.SetText("binding", Write(shortcut.Modifiers, shortcut.Key));
        }

        var others = settings.GetList(ListName).Where(path => !IsOwn(path));
        isDone &= settings.SetList(ListName, others.Concat(shortcuts.Select(shortcut => PathOf(shortcut.Command))));
        foreach (var command in AppCommand.All.Except(shortcuts.Select(shortcut => shortcut.Command)))
        {
            using var unused = OpenCustom(PathOf(command));
            foreach (var name in new[] { "name", "command", "binding" }) unused?.Reset(name);
        }

        GnomeSettings.Save();
        return isDone;
    }

    /// <summary>The combination as GNOME writes it, for example &lt;Shift&gt;&lt;Alt&gt;q.</summary>
    internal static string Write(HotkeyModifiers modifiers, HotkeyKey key)
    {
        var names = new[]
        {
            (HotkeyModifiers.Control, "<Control>"), (HotkeyModifiers.Shift, "<Shift>"),
            (HotkeyModifiers.Alt, "<Alt>"), (HotkeyModifiers.Windows, "<Super>"),
        };
        return string.Concat(names.Where(name => modifiers.HasFlag(name.Item1)).Select(name => name.Item2)) + KeyNames.ToXkb(key);
    }

    /// <summary>Whether the combination is somewhere in the text of a setting.</summary>
    internal static bool Contains(string text, HotkeyModifiers modifiers, HotkeyKey key) => Combination().Matches(text).Any(match =>
    {
        var found = match.Groups["modifier"].Captures.Aggregate(HotkeyModifiers.None, (all, name) => all | name.Value.ToLowerInvariant() switch
        {
            "control" or "ctrl" or "primary" => HotkeyModifiers.Control,
            "shift" => HotkeyModifiers.Shift,
            "alt" or "mod1" => HotkeyModifiers.Alt,
            "super" or "mod4" => HotkeyModifiers.Windows,
            _ => HotkeyModifiers.None,
        });
        var name = match.Groups["key"].Value switch
        {
            // Two names of the same key
            "Page_Up" => "Prior",
            "Page_Down" => "Next",
            var other => other,
        };
        return found == modifiers && name.Equals(KeyNames.ToXkb(key), StringComparison.OrdinalIgnoreCase);
    });

    private static IEnumerable<string> ReadAll(string group)
    {
        using var settings = GnomeSettings.TryOpen(group);
        return settings?.GetAll() ?? [];
    }

    private static GnomeSettings? OpenCustom(string path) => GnomeSettings.TryOpen(MediaKeys + ".custom-keybinding", path);

    private static bool IsOwn(string path) => path.StartsWith(OwnPathStart, StringComparison.Ordinal);

    private static string PathOf(string command) => $"{OwnPathStart}{command}/";

    [GeneratedRegex(@"(?:<(?<modifier>\w+)>)*(?<key>\w+)")]
    private static partial Regex Combination();
}
