using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Glossover.App.Controls;

/// <summary>
/// A panel that looks like frosted glass. It draws a blurred picture of what is behind,
/// so it works even when transparency effects are turned off in Windows.
/// </summary>
public sealed class GlassPanel : Decorator
{
    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius), typeof(double), typeof(GlassPanel),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding), typeof(Thickness), typeof(GlassPanel),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty BackdropProperty = DependencyProperty.Register(
        nameof(Backdrop), typeof(ImageSource), typeof(GlassPanel),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush Tint = Frozen(Color.FromArgb(0x9E, 0x1E, 0x1E, 0x22));
    private static readonly Pen Edge = FrozenPen(Color.FromArgb(0x59, 0, 0, 0));
    private static readonly Pen Highlight = FrozenPen(Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF));

    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>A blurred picture of the area given by <see cref="BackdropArea"/>.</summary>
    public ImageSource? Backdrop
    {
        get => (ImageSource?)GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    /// <summary>Where the picture lies, relative to the top left corner of this panel.</summary>
    public Rect BackdropArea { get; set; }

    protected override Size MeasureOverride(Size constraint)
    {
        double x = Padding.Left + Padding.Right, y = Padding.Top + Padding.Bottom;
        if (Child is null) return new Size(x, y);
        Child.Measure(new Size(Math.Max(0, constraint.Width - x), Math.Max(0, constraint.Height - y)));
        return new Size(Child.DesiredSize.Width + x, Child.DesiredSize.Height + y);
    }

    protected override Size ArrangeOverride(Size size)
    {
        Child?.Arrange(new Rect(
            Padding.Left, Padding.Top,
            Math.Max(0, size.Width - Padding.Left - Padding.Right),
            Math.Max(0, size.Height - Padding.Top - Padding.Bottom)));
        return size;
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var bounds = new Rect(RenderSize);
        var radius = Math.Min(CornerRadius, bounds.Height / 2);

        if (Backdrop is not null)
        {
            var picture = new ImageBrush(Backdrop)
            {
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = BackdropArea,
                Stretch = Stretch.Fill,
            };
            drawing.DrawRoundedRectangle(picture, null, bounds, radius, radius);
        }

        drawing.DrawRoundedRectangle(Tint, null, bounds, radius, radius);
        if (bounds.Width < 4 || bounds.Height < 4) return;
        bounds.Inflate(-0.5, -0.5);
        drawing.DrawRoundedRectangle(null, Edge, bounds, radius - 0.5, radius - 0.5);
        bounds.Inflate(-1, -1);
        drawing.DrawRoundedRectangle(null, Highlight, bounds, radius - 1.5, radius - 1.5);
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Pen FrozenPen(Color color)
    {
        var pen = new Pen(Frozen(color), 1);
        pen.Freeze();
        return pen;
    }
}
