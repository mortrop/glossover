using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;
using Glossover.Core.Imaging;

namespace Glossover.Linux.App.Controls;

internal static class Pictures
{
    private static readonly Vector NormalDpi = new(96, 96);

    public static unsafe Bitmap ToBitmap(this ImageFrame frame)
    {
        fixed (byte* pixels = frame.Pixels)
        {
            return new Bitmap(
                PixelFormat.Bgra8888, AlphaFormat.Opaque, (nint)pixels, new PixelSize(frame.Width, frame.Height), NormalDpi, frame.Stride);
        }
    }

    public static IImmutableSolidColorBrush ToBrush(this Rgb color) =>
        new ImmutableSolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
}
