using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Glossover.Linux.App.Controls;

/// <summary>An icon and a text, for buttons on a bar. A hint, such as the name of a key, can follow.</summary>
public sealed class IconLabel : StackPanel
{
    private readonly PathIcon _icon = new() { Margin = new(0, 0, 8, 0) };
    private readonly TextBlock _text = new();
    private readonly TextBlock _hint = new() { FontSize = 12, Opacity = 0.6, Margin = new(8, 0, 0, 0), IsVisible = false };

    public IconLabel()
    {
        Orientation = Orientation.Horizontal;
        Children.AddRange([_icon, _text, _hint]);
    }

    public Geometry? Icon
    {
        get => _icon.Data;
        set => _icon.Data = value!;
    }

    public string? Text
    {
        get => _text.Text;
        set => _text.Text = value;
    }

    public string? Hint
    {
        get => _hint.Text;
        set
        {
            _hint.Text = value;
            _hint.IsVisible = !string.IsNullOrEmpty(value);
        }
    }

    public IBrush? Color
    {
        get => _icon.Foreground;
        set => _icon.Foreground = value;
    }
}
