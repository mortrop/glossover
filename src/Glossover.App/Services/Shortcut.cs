using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;
using Glossover.Windows;

namespace Glossover.App.Services;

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
public sealed record Shortcut(HotkeyModifiers Modifiers, Key Key)
{
    public int VirtualKey => KeyInterop.VirtualKeyFromKey(Key);

    public ShortcutProblem Problem
    {
        get
        {
            var isFunctionKey = Key is >= Key.F1 and <= Key.F24;
            if (!isFunctionKey && (Modifiers & ~HotkeyModifiers.Shift) == 0) return ShortcutProblem.NeedsModifier;
            if (!isFunctionKey && Modifiers.HasFlag(HotkeyModifiers.Alt | HotkeyModifiers.Control))
                return ShortcutProblem.TypesLetters;
            return Modifiers == HotkeyModifiers.Alt && Key is Key.F4 or Key.Tab or Key.Escape or Key.Space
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
        return Enum.TryParse<Key>(name, ignoreCase: true, out var key) && key != Key.None && char.IsLetter(name[0])
            ? new Shortcut(modifiers, key)
            : null;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Windows)) parts.Add("Win");
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        parts.Add(Key is >= Key.D0 and <= Key.D9 ? Key.ToString()[1..] : Key.ToString());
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
