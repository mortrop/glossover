namespace Glossover.Core.Imaging;

public readonly record struct Rgb(byte R, byte G, byte B)
{
    public double Luminance => (0.299 * R + 0.587 * G + 0.114 * B) / 255;

    /// <summary>The largest difference among the three channels, 0 to 255.</summary>
    public int DistanceTo(Rgb other) => Math.Max(
        Math.Abs(R - other.R), Math.Max(Math.Abs(G - other.G), Math.Abs(B - other.B)));
}
