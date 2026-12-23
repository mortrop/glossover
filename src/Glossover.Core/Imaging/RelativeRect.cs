namespace Glossover.Core.Imaging;

/// <summary>A part of a window as fractions of its size, so it stays right after resizing.</summary>
public readonly record struct RelativeRect(double X, double Y, double Width, double Height)
{
    public static readonly RelativeRect Whole = new(0, 0, 1, 1);

    /// <summary>Describes the part of the window that the area covers.</summary>
    public static RelativeRect Of(PixelRect area, PixelRect window)
    {
        var part = area.Intersect(window);
        return part.IsEmpty || part == window
            ? Whole
            : new(
                (double)(part.X - window.X) / window.Width, (double)(part.Y - window.Y) / window.Height,
                (double)part.Width / window.Width, (double)part.Height / window.Height);
    }

    public PixelRect In(PixelRect window) => PixelRect.FromEdges(
        window.X + (int)Math.Round(X * window.Width), window.Y + (int)Math.Round(Y * window.Height),
        window.X + (int)Math.Round((X + Width) * window.Width),
        window.Y + (int)Math.Round((Y + Height) * window.Height));
}
