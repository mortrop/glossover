using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Glossover.Linux.App.Controls;

/// <summary>The top of a window: its name, a short note and the button that closes it.</summary>
public sealed partial class WindowTitle : UserControl
{
    public WindowTitle() => InitializeComponent();

    public string? Text
    {
        get => TitleText.Text;
        set => TitleText.Text = value;
    }

    public string? Details
    {
        get => DetailsText.Text;
        set => DetailsText.Text = value;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => (TopLevel.GetTopLevel(this) as Window)?.Close();
}
