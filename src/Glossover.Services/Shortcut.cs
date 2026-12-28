using System.Text.Json;
using System.Text.Json.Serialization;
using Glossover.Core.Input;

namespace Glossover.Services;

public enum ShortcutProblem
{
    None,

    /// <summary>A plain key would stop working for typing.</summary>
    NeedsModifier,

    /// <summary>Ctrl+Alt is the same as the right Alt, which types letters such as "ą".</summary>
    TypesLetters,

    /// <summary>Windows needs this one.</summary>
    Reserved,
}

/// <summary>A key combination, written like "Alt+Q".</summary>
[JsonConverter(typeof(Converter))]
public sealed record Shortcut(HotkeyModifiers Modifiers, HotkeyKey Key)
{
    // Older versions could write other names of the same keys
    private static readonly Dictionary<string, HotkeyKey> OtherNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Return"] = HotkeyKey.Enter,
        ["Capital"] = HotkeyKey.CapsLock,
        ["Prior"] = HotkeyKey.PageUp,
        ["Next"] = HotkeyKey.PageDown,
        ["Snapshot"] = HotkeyKey.PrintScreen,
        ["OemSemicolon"] = HotkeyKey.Oem1,
        ["OemQuestion"] = HotkeyKey.Oem2,
        ["OemTilde"] = HotkeyKey.Oem3,
        ["OemOpenBrackets"] = HotkeyKey.Oem4,
        ["OemPipe"] = HotkeyKey.Oem5,
        ["OemCloseBrackets"] = HotkeyKey.Oem6,
        ["OemQuotes"] = HotkeyKey.Oem7,
        ["OemBackslash"] = HotkeyKey.Oem102,
    };

    public ShortcutProblem Problem
    {
        get
        {
            var isFunctionKey = Key is >= HotkeyKey.F1 and <= HotkeyKey.F24;
            if (!isFunctionKey && (Modifiers & ~HotkeyModifiers.Shift) == 0) return ShortcutProblem.NeedsModifier;
            if (!isFunctionKey && Modifiers.HasFlag(HotkeyModifiers.Alt | HotkeyModifiers.Control))
                return ShortcutProblem.TypesLetters;
            return Modifiers == HotkeyModifiers.Alt && Key is HotkeyKey.F4 or HotkeyKey.Tab or HotkeyKey.Escape or HotkeyKey.Space
                ? ShortcutProblem.Reserved
                : ShortcutProblem.None;
        }
    }

    public static Shortcut? TryParse(string? text)
    {
        var modifiers = HotkeyModifiers.None;
        var parts = (text ?? "").Split('+', StringSplitOptions.TrimEntries);
        foreach (var part in parts[..^1])
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl": modifiers |= HotkeyModifiers.Control; break;
                case "alt": modifiers |= HotkeyModifiers.Alt; break;
                case "shift": modifiers |= HotkeyModifiers.Shift; break;
                case "win": modifiers |= HotkeyModifiers.Windows; break;
                default: return null;
            }
        }

        var name = parts[^1] is [>= '0' and <= '9'] digit ? "D" + digit : parts[^1];
        var isKey = OtherNames.TryGetValue(name, out var key)
            || (Enum.TryParse(name, ignoreCase: true, out key) && char.IsLetter(name[0]));
        return isKey ? new Shortcut(modifiers, key) : null;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Windows)) parts.Add("Win");
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        parts.Add(Key is >= HotkeyKey.D0 and <= HotkeyKey.D9 ? Key.ToString()[1..] : Key.ToString());
        return string.Join('+', parts);
    }

    /// <summary>A text that makes no sense counts as no shortcut, so that other settings survive.</summary>
    private sealed class Converter : JsonConverter<Shortcut?>
    {
        public override Shortcut? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
            TryParse(reader.GetString());

        public override void Write(Utf8JsonWriter writer, Shortcut? value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value?.ToString());
    }
}
