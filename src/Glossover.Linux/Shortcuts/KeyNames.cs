using Glossover.Core.Input;

namespace Glossover.Linux.Shortcuts;

/// <summary>Names of keys that Linux desktops use.</summary>
internal static class KeyNames
{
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
}
