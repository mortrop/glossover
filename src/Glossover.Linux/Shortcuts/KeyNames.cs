using Glossover.Core.Input;

namespace Glossover.Linux.Shortcuts;

/// <summary>Names of keys that Linux desktops use.</summary>
internal static class KeyNames
{
    private const int OnNumPad = 0x20000000;

    private static readonly Dictionary<HotkeyKey, string> Special = new()
    {
        [HotkeyKey.Back] = "BackSpace",
        [HotkeyKey.Enter] = "Return",
        [HotkeyKey.CapsLock] = "Caps_Lock",
        [HotkeyKey.Space] = "space",
        [HotkeyKey.PageUp] = "Prior",
        [HotkeyKey.PageDown] = "Next",
        [HotkeyKey.PrintScreen] = "Print",
        [HotkeyKey.Apps] = "Menu",
        [HotkeyKey.Multiply] = "KP_Multiply",
        [HotkeyKey.Add] = "KP_Add",
        [HotkeyKey.Separator] = "KP_Separator",
        [HotkeyKey.Subtract] = "KP_Subtract",
        [HotkeyKey.Decimal] = "KP_Decimal",
        [HotkeyKey.Divide] = "KP_Divide",
        [HotkeyKey.NumLock] = "Num_Lock",
        [HotkeyKey.Scroll] = "Scroll_Lock",
        [HotkeyKey.Oem1] = "semicolon",
        [HotkeyKey.OemPlus] = "equal",
        [HotkeyKey.OemComma] = "comma",
        [HotkeyKey.OemMinus] = "minus",
        [HotkeyKey.OemPeriod] = "period",
        [HotkeyKey.Oem2] = "slash",
        [HotkeyKey.Oem3] = "grave",
        [HotkeyKey.Oem4] = "bracketleft",
        [HotkeyKey.Oem5] = "backslash",
        [HotkeyKey.Oem6] = "bracketright",
        [HotkeyKey.Oem7] = "apostrophe",
        [HotkeyKey.Oem102] = "less",
        [HotkeyKey.VolumeMute] = "XF86AudioMute",
        [HotkeyKey.VolumeDown] = "XF86AudioLowerVolume",
        [HotkeyKey.VolumeUp] = "XF86AudioRaiseVolume",
        [HotkeyKey.MediaNextTrack] = "XF86AudioNext",
        [HotkeyKey.MediaPreviousTrack] = "XF86AudioPrev",
        [HotkeyKey.MediaStop] = "XF86AudioStop",
        [HotkeyKey.MediaPlayPause] = "XF86AudioPlay",
    };

    /// <summary>The name of the key in xkbcommon, such as "q" or "F9".</summary>
    public static string ToXkb(HotkeyKey key) => key switch
    {
        >= HotkeyKey.A and <= HotkeyKey.Z => key.ToString().ToLowerInvariant(),
        >= HotkeyKey.D0 and <= HotkeyKey.D9 => key.ToString()[1..],
        >= HotkeyKey.NumPad0 and <= HotkeyKey.NumPad9 => "KP_" + key.ToString()[^1],
        _ => Special.GetValueOrDefault(key) ?? key.ToString(),
    };

    // Numbers from the enumeration Qt::Key
    private static readonly Dictionary<HotkeyKey, int> QtKeys = new()
    {
        [HotkeyKey.Escape] = 0x01000000,
        [HotkeyKey.Tab] = 0x01000001,
        [HotkeyKey.Back] = 0x01000003,
        [HotkeyKey.Enter] = 0x01000004,
        [HotkeyKey.Insert] = 0x01000006,
        [HotkeyKey.Delete] = 0x01000007,
        [HotkeyKey.Pause] = 0x01000008,
        [HotkeyKey.PrintScreen] = 0x01000009,
        [HotkeyKey.Home] = 0x01000010,
        [HotkeyKey.End] = 0x01000011,
        [HotkeyKey.Left] = 0x01000012,
        [HotkeyKey.Up] = 0x01000013,
        [HotkeyKey.Right] = 0x01000014,
        [HotkeyKey.Down] = 0x01000015,
        [HotkeyKey.PageUp] = 0x01000016,
        [HotkeyKey.PageDown] = 0x01000017,
        [HotkeyKey.CapsLock] = 0x01000024,
        [HotkeyKey.NumLock] = 0x01000025,
        [HotkeyKey.Scroll] = 0x01000026,
        [HotkeyKey.Apps] = 0x01000055,
        [HotkeyKey.BrowserBack] = 0x01000061,
        [HotkeyKey.BrowserForward] = 0x01000062,
        [HotkeyKey.BrowserStop] = 0x01000063,
        [HotkeyKey.BrowserRefresh] = 0x01000064,
        [HotkeyKey.VolumeDown] = 0x01000070,
        [HotkeyKey.VolumeMute] = 0x01000071,
        [HotkeyKey.VolumeUp] = 0x01000072,
        [HotkeyKey.MediaPlayPause] = 0x01000080,
        [HotkeyKey.MediaStop] = 0x01000081,
        [HotkeyKey.MediaPreviousTrack] = 0x01000082,
        [HotkeyKey.MediaNextTrack] = 0x01000083,
        [HotkeyKey.BrowserHome] = 0x01000090,
        [HotkeyKey.BrowserFavorites] = 0x01000091,
        [HotkeyKey.BrowserSearch] = 0x01000092,
        [HotkeyKey.Multiply] = OnNumPad | '*',
        [HotkeyKey.Add] = OnNumPad | '+',
        [HotkeyKey.Separator] = OnNumPad | ',',
        [HotkeyKey.Subtract] = OnNumPad | '-',
        [HotkeyKey.Decimal] = OnNumPad | '.',
        [HotkeyKey.Divide] = OnNumPad | '/',
        [HotkeyKey.Oem1] = ';',
        [HotkeyKey.OemPlus] = '=',
        [HotkeyKey.OemComma] = ',',
        [HotkeyKey.OemMinus] = '-',
        [HotkeyKey.OemPeriod] = '.',
        [HotkeyKey.Oem2] = '/',
        [HotkeyKey.Oem3] = '`',
        [HotkeyKey.Oem4] = '[',
        [HotkeyKey.Oem5] = '\\',
        [HotkeyKey.Oem6] = ']',
        [HotkeyKey.Oem7] = '\'',
        [HotkeyKey.Oem102] = '<',
    };

    /// <summary>The combination as one number of Qt.</summary>
    public static int ToQt(HotkeyModifiers modifiers, HotkeyKey key)
    {
        const int shift = 0x02000000, control = 0x04000000, alt = 0x08000000, super = 0x10000000, firstFunctionKey = 0x01000030;
        var number = key switch
        {
            // Letters, digits and the space have the numbers of characters
            HotkeyKey.Space or (>= HotkeyKey.D0 and <= HotkeyKey.D9) or (>= HotkeyKey.A and <= HotkeyKey.Z) => (int)key,
            >= HotkeyKey.NumPad0 and <= HotkeyKey.NumPad9 => OnNumPad | '0' + (key - HotkeyKey.NumPad0),
            >= HotkeyKey.F1 and <= HotkeyKey.F24 => firstFunctionKey + (key - HotkeyKey.F1),
            _ => QtKeys.GetValueOrDefault(key),
        };
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) number |= shift;
        if (modifiers.HasFlag(HotkeyModifiers.Control)) number |= control;
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) number |= alt;
        if (modifiers.HasFlag(HotkeyModifiers.Windows)) number |= super;
        return number;
    }
}
