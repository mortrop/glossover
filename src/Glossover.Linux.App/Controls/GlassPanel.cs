using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace Glossover.Linux.App.Controls;

/// <summary>
/// A panel that looks like frosted glass. It draws a blurred picture of what is behind, or is
/// only a little transparent when there is no such picture.
/// </summary>
public sealed class GlassPanel : Decorator
{
    public static readonly StyledProperty<IImage?> BackdropProperty =
        AvaloniaProperty.Register<GlassPanel, IImage?>(nameof(Backdrop));

    private const double Radius = 16;

    private static readonly IImmutableBrush Tint = new ImmutableSolidColorBrush(Color.FromArgb(0xD1, 0x1E, 0x1E, 0x22));
    private static readonly IImmutableBrush Plain = new ImmutableSolidColorBrush(Color.FromArgb(0xFA, 0x1E, 0x1E, 0x22));
    private static readonly ImmutablePen Edge = new(new ImmutableSolidColorBrush(Color.FromArgb(0x59, 0, 0, 0)));
    private static readonly ImmutablePen Highlight = new(new ImmutableSolidColorBrush(Color.FromArgb(0x3D, 0xFF, 0xFF, 0xFF)));

    static GlassPanel() => AffectsRender<GlassPanel>(BackdropProperty);

    /// <summary>A blurred picture of the area given by <see cref="BackdropArea"/>.</summary>
    public IImage? Backdrop
    {
        get => GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    /// <summary>Where the picture lies, relative to the top left corner of this panel.</summary>
    public Rect BackdropArea { get; set; }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        var radius = Math.Min(Radius, bounds.Height / 2);
        if (Backdrop is { } picture)
        {
            using var clip = context.PushClip(new RoundedRect(bounds, radius));
            context.DrawImage(picture, new Rect(picture.Size), BackdropArea);
        }

        context.DrawRectangle(Backdrop is null ? Plain : Tint, null, bounds, radius, radius);
        if (bounds.Width < 4 || bounds.Height < 4) return;
        context.DrawRectangle(null, Edge, bounds.Deflate(0.5), radius - 0.5, radius - 0.5);
        context.DrawRectangle(null, Highlight, bounds.Deflate(1.5), radius - 1.5, radius - 1.5);
    }
}
