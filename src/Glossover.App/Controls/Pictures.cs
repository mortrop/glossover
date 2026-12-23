using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glossover.Core.Imaging;

namespace Glossover.App.Controls;

internal static class Pictures
{
    public static BitmapSource ToBitmap(this ImageFrame frame)
    {
        var bitmap = BitmapSource.Create(
            frame.Width, frame.Height, 96, 96, PixelFormats.Bgr32, null, frame.Pixels, frame.Stride);
        bitmap.Freeze();
        return bitmap;
    }

    public static SolidColorBrush ToBrush(this Rgb color)
    {
        var brush = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }
}
