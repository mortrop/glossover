using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Glossover.Core.Input;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>Shows a shortcut. After a click it waits for new keys.</summary>
public sealed class ShortcutBox : Button
{
    private Shortcut? _shortcut;
    private bool _isRecording;

    public ShortcutBox()
    {
        Classes.Add("value");
        MinWidth = 160;
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
        AddHandler(KeyDownEvent, OnKey, RoutingStrategies.Tunnel);
        LostFocus += (_, _) => SetRecording(false);
    }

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

    protected override Type StyleKeyOverride => typeof(Button);

    protected override void OnClick()
    {
        base.OnClick();
        Focus();
        SetRecording(true);
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (!_isRecording) return;
        e.Handled = true;
        var isModifier = e.Key is Key.LeftAlt or Key.RightAlt or Key.LeftCtrl or Key.RightCtrl
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin;
        if (isModifier) return;

        var modifiers = Read(e.KeyModifiers);
        if (modifiers == HotkeyModifiers.None && e.Key == Key.Escape)
        {
            SetRecording(false);
            return;
        }

        // The keys have the same names here
        if (Shortcut.TryParse(e.Key.ToString()) is not { } pressed) return;
        var isRemoved = modifiers == HotkeyModifiers.None && e.Key is Key.Delete or Key.Back;
        Entered?.Invoke(isRemoved ? null : pressed with { Modifiers = modifiers });
        SetRecording(false);
    }

    private static HotkeyModifiers Read(KeyModifiers pressed)
    {
        var result = HotkeyModifiers.None;
        if (pressed.HasFlag(KeyModifiers.Alt)) result |= HotkeyModifiers.Alt;
        if (pressed.HasFlag(KeyModifiers.Control)) result |= HotkeyModifiers.Control;
        if (pressed.HasFlag(KeyModifiers.Shift)) result |= HotkeyModifiers.Shift;
        if (pressed.HasFlag(KeyModifiers.Meta)) result |= HotkeyModifiers.Windows;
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
