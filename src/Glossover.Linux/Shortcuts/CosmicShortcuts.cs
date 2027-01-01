using System.Text;
using System.Text.RegularExpressions;
using Glossover.Core.Input;

namespace Glossover.Linux.Shortcuts;

/// <summary>A combination of keys that starts a program.</summary>
/// <param name="Modifiers">Keys to hold.</param>
/// <param name="Key">The main key.</param>
/// <param name="Name">Shown in the settings of the desktop.</param>
/// <param name="Command">What to start.</param>
public sealed record DesktopShortcut(HotkeyModifiers Modifiers, HotkeyKey Key, string Name, string Command);

/// <summary>
/// Shortcuts in the settings of COSMIC. Programs cannot ask COSMIC for shortcuts of their own yet,
/// so they are added to the list that the user can also edit under Keyboard → Custom shortcuts.
/// </summary>
/// <param name="path">The list of the user.</param>
/// <param name="systemPath">The shortcuts that COSMIC has from the beginning.</param>
public sealed partial class CosmicShortcuts(string? path = null, string? systemPath = null)
{
    private const string Prefix = "Glossover: ";
    private const string Folder = "cosmic/com.system76.CosmicSettings.Shortcuts/v1";

    private readonly string _path = path ?? Path.Combine(UserFolders.Config, Folder, "custom");
    private readonly string _systemPath = systemPath ?? Path.Combine("/usr/share", Folder, "defaults");

    public static bool IsUsed =>
        Environment.GetEnvironmentVariable("XDG_CURRENT_DESKTOP")?.Contains("COSMIC", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Whether the user has let the app add its shortcuts.</summary>
    public bool AreAdded => TrySplit(ReadFile(_path), out var entries) && entries.Exists(IsOwn);

    /// <summary>Whether the keys already do something else.</summary>
    public bool IsTaken(HotkeyModifiers modifiers, HotkeyKey key) =>
        new[] { _path, _systemPath }.Any(file => TrySplit(ReadFile(file), out var entries)
            && entries.Exists(entry => !IsOwn(entry) && Matches(entry, modifiers, key)));

    /// <summary>
    /// Replaces the shortcuts of this app and leaves all others as they are. Returns false when the
    /// file cannot be read or written, and then changes nothing.
    /// </summary>
    public bool Set(IReadOnlyCollection<DesktopShortcut> shortcuts)
    {
        if (!TrySplit(ReadFile(_path), out var entries)) return false;
        entries.RemoveAll(IsOwn);
        entries.AddRange(shortcuts.Select(Write));

        var text = new StringBuilder("{\n");
        foreach (var entry in entries) text.Append("    ").Append(entry).Append(",\n");
        text.Append("}\n");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path + ".glossover", text.ToString());
            File.Move(_path + ".glossover", _path, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? ReadFile(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return "{}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    // The file is a map in the format RON. Its entries are kept as text, so that nothing is lost.
    private static bool TrySplit(string? text, out List<string> entries)
    {
        entries = [];
        text = text?.Trim();
        if (text is null || !text.StartsWith('{') || !text.EndsWith('}')) return false;

        var inside = text[1..^1];
        int start = 0, depth = 0;
        for (var i = 0; i < inside.Length; i++)
        {
            switch (inside[i])
            {
                case '"':
                    for (i++; i < inside.Length && inside[i] != '"'; i++)
                    {
                        if (inside[i] == '\\') i++;
                    }

                    break;
                case '(' or '[' or '{': depth++; break;
                case ')' or ']' or '}': depth--; break;
                case ',' when depth == 0:
                    entries.Add(inside[start..i].Trim());
                    start = i + 1;
                    break;
            }
        }

        if (inside[start..].Trim() is { Length: > 0 } last) entries.Add(last);
        entries.RemoveAll(entry => entry.Length == 0);
        return depth == 0;
    }

    private static bool IsOwn(string entry) => entry.Contains($"description: Some(\"{Prefix}", StringComparison.Ordinal);

    private static bool Matches(string entry, HotkeyModifiers modifiers, HotkeyKey key)
    {
        if (Combination().Match(entry) is not { Success: true } found) return false;
        var used = found.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return used.ToHashSet().SetEquals(NamesOf(modifiers))
            && found.Groups[2].Value.Equals(KeyNames.ToXkb(key), StringComparison.OrdinalIgnoreCase);
    }

    private static string Write(DesktopShortcut shortcut) => $"""
        (
                modifiers: [{string.Join(", ", NamesOf(shortcut.Modifiers))}],
                key: "{KeyNames.ToXkb(shortcut.Key)}",
                description: Some("{Escape(Prefix + shortcut.Name)}"),
            ): Spawn("{Escape(shortcut.Command)}")
        """;

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static IEnumerable<string> NamesOf(HotkeyModifiers modifiers)
    {
        if (modifiers.HasFlag(HotkeyModifiers.Windows)) yield return "Super";
        if (modifiers.HasFlag(HotkeyModifiers.Control)) yield return "Ctrl";
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) yield return "Alt";
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) yield return "Shift";
    }

    [GeneratedRegex("""^\(\s*modifiers:\s*\[([^\]]*)\],\s*key:\s*"([^"]*)""")]
    private static partial Regex Combination();
}
