using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;
using Glossover.Windows;

namespace Glossover.App.Controls;

/// <summary>
/// An ordinary window made of a <see cref="GlassPanel"/> called "Glass". It can be dragged by
/// any empty place and closed with Esc.
/// </summary>
public abstract class GlassWindow : Window
{
    private const double ShadowMargin = 24;
    private const int BlurFactor = 8;

    protected GlassWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        SizeToContent = SizeToContent.WidthAndHeight;
        MaxHeight = SystemParameters.WorkArea.Height;
        UseLayoutRounding = true;
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Glossover;component/Glossover.ico"));
    }

    /// <summary>Uses a blurred picture as the background of the window.</summary>
    /// <param name="behind">What is on the screen under the whole window.</param>
    public void SetBackdrop(ImageFrame behind)
    {
        var glass = (GlassPanel)FindName("Glass");
        glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        glass.Backdrop = Blur.Shrink(behind, BlurFactor, radius: 3).ToBitmap();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        UpdateLayout();
        var area = WindowPlacement.GetBounds(new WindowInteropHelper(this).Handle);
        if (!area.IsEmpty && ScreenCapture.TryTake(area) is { } behind) SetBackdrop(behind);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) Close();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        DragMove();
    }

    protected void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
