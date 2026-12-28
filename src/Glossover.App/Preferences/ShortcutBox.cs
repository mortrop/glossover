using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Glossover.Core.Input;
using Glossover.Services;

namespace Glossover.App.Preferences;

/// <summary>Shows a shortcut. After a click it waits for new keys.</summary>
public sealed class ShortcutBox : Button
{
    private Shortcut? _shortcut;
    private bool _isRecording;

    /// <summary>Raised when the box starts or stops listening to the keyboard.</summary>
    public event Action<bool>? RecordingChanged;

    /// <summary>The user pressed keys, or null to have no shortcut.</summary>
    public event Action<Shortcut?>? Entered;

    public Shortcut? Shortcut
    {
        get => _shortcut;
        set
        {
            _shortcut = value;
            ShowText();
        }
    }

    protected override void OnClick()
    {
        base.OnClick();
        Focus();
        SetRecording(true);
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        SetRecording(false);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!_isRecording)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        e.Handled = true;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var isModifier = key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;
        if (isModifier) return;

        var modifiers = PressedModifiers();
        if (modifiers == HotkeyModifiers.None && key == Key.Escape)
        {
            SetRecording(false);
            return;
        }

        var isRemoved = modifiers == HotkeyModifiers.None && key is Key.Delete or Key.Back;
        var code = (HotkeyKey)KeyInterop.VirtualKeyFromKey(key);
        if (!Enum.IsDefined(code)) return;
        Entered?.Invoke(isRemoved ? null : new Shortcut(modifiers, code));
        SetRecording(false);
    }

    private static HotkeyModifiers PressedModifiers()
    {
        var result = HotkeyModifiers.None;
        var pressed = Keyboard.Modifiers;
        if (pressed.HasFlag(ModifierKeys.Alt)) result |= HotkeyModifiers.Alt;
        if (pressed.HasFlag(ModifierKeys.Control)) result |= HotkeyModifiers.Control;
        if (pressed.HasFlag(ModifierKeys.Shift)) result |= HotkeyModifiers.Shift;
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin)) result |= HotkeyModifiers.Windows;
        return result;
    }

    private void SetRecording(bool isRecording)
    {
        if (isRecording == _isRecording) return;
        _isRecording = isRecording;
        ShowText();
        RecordingChanged?.Invoke(isRecording);
    }

    private void ShowText() =>
        Content = _isRecording ? Strings.PressKeys : _shortcut?.ToString() ?? Strings.NoShortcut;
}
