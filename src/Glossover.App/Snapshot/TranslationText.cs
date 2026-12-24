using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.App.Snapshot;

/// <summary>Draws one translation in the place, size and colours of the original.</summary>
internal static class TranslationText
{
    private const double PaddingToLineHeight = 0.13;
    private const double MinShrink = 0.6;
    private const double Corner = 3;
    private const double PlateCorner = 8;
    private const double MinPlateFont = 14;
    private const double MinPlateLimit = 320;

    private static readonly Brush PlateBrush = new Rgb(20, 20, 24).ToBrush();
    private static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");

    public static FrameworkElement Create(
        TranslatedBlock block, int offsetX, int offsetY, double scale, double pixelsPerDip)
    {
        var original = block.Source.Bounds;
        double width = block.Area.Width / scale, height = original.Height / scale;
        // Found areas start a little before the first letter
        var padding = block.Source.LineHeight / scale * PaddingToLineHeight;
        var textWidth = width - 2 * padding;
        var isLabel = block.Source.Lines.Count == 1;
        var lineHeight = isLabel
            ? height
            : (original.Height - block.Source.LineHeight) / (block.Source.Lines.Count - 1) / scale;

        // A label stays at the edge where it was, so that a menu is still even. A paragraph
        // starts where its language does.
        var direction = TextDirection.Of(block.Translation);
        var startsAtOriginalEdge = !isLabel || direction == TextDirection.Of(block.Source.Text);

        var weight = block.Source.IsBold ? FontWeights.Bold : FontWeights.Normal;
        var face = new Typeface(Font, FontStyles.Normal, weight, FontStretches.Normal);
        var text = new FormattedText(
            block.Translation, CultureInfo.CurrentUICulture, direction, face, 10, Brushes.Black, pixelsPerDip);
        var largest = block.FontSize / scale;
        var size = largest;
        for (; size > largest * MinShrink; size -= 0.5)
        {
            text.SetFontSize(size);
            text.MaxTextWidth = isLabel ? 0 : textWidth;
            if (isLabel ? text.WidthIncludingTrailingWhitespace <= textWidth : LineCount(text) * lineHeight <= height + 1) break;
            if (!isLabel) lineHeight = Math.Min(lineHeight, size * 1.5);
        }

        text.SetFontSize(size);
        var label = new TextBlock
        {
            Text = block.Translation,
            FontFamily = Font,
            FontSize = size,
            FontWeight = weight,
            Foreground = block.Colors.Text.ToBrush(),
            TextWrapping = isLabel ? TextWrapping.NoWrap : TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FlowDirection = direction,

            // "Left" is where the text begins, which is on the right in Arabic
            TextAlignment = block.Source.IsCentered ? TextAlignment.Center
                : startsAtOriginalEdge ? TextAlignment.Left
                : TextAlignment.Right,
            VerticalAlignment = isLabel || block.Source.IsCentered ? VerticalAlignment.Center : VerticalAlignment.Top,
            Margin = new Thickness(padding, 0, padding, 0),
        };
        if (!isLabel)
        {
            // The last line has to fit completely, or everything after the line before it is cut.
            // Whole pixels, because the height of the text is rounded too.
            var lines = LineCount(text);
            if (lines * lineHeight <= height + 1) lineHeight = Math.Min(lineHeight, height / lines);
            label.LineHeight = Math.Floor(lineHeight * scale) / scale;
            label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        }

        // Letters like "g" need room even if the original had none of them
        var coverHeight = Math.Max(height, size * Font.LineSpacing);
        var needed = isLabel ? text.WidthIncludingTrailingWhitespace + 2 * padding + 1 : width;
        var cover = new Border
        {
            Background = block.Colors.Background.ToBrush(),
            CornerRadius = new CornerRadius(Corner),
            Width = Math.Min(width, Math.Max(original.Width / scale, needed)),
            Height = coverHeight,
            Child = label,
        };
        var left = original.X / scale;
        if (TextDirection.Of(block.Source.Text) == FlowDirection.RightToLeft) left = original.Right / scale - cover.Width;
        Canvas.SetLeft(cover, offsetX / scale + left);
        Canvas.SetTop(cover, (offsetY + original.Y) / scale - (coverHeight - height) / 2);
        return cover;
    }

    /// <summary>
    /// Draws a translation on a dark plate. Used over moving pictures, where a cover in
    /// the colour of the background would never fit.
    /// </summary>
    /// <param name="block">What to draw.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="availableWidth">Width of the translated place, in WPF units.</param>
    public static FrameworkElement CreatePlate(TranslatedBlock block, double scale, double availableWidth)
    {
        var original = block.Source.Bounds;
        double width = original.Width / scale, height = original.Height / scale;
        var plate = new Border
        {
            Background = PlateBrush,
            CornerRadius = new CornerRadius(PlateCorner),
            Padding = new Thickness(12, 4, 12, 4),
            MinWidth = width,
            MinHeight = height,
            MaxWidth = Math.Max(width, Math.Min(availableWidth, Math.Max(width * 1.5, MinPlateLimit))),
            Child = new TextBlock
            {
                Text = block.Translation,
                FontFamily = Font,
                FontSize = Math.Max(MinPlateFont, block.FontSize / scale),
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                TextWrapping = TextWrapping.Wrap,
                FlowDirection = TextDirection.Of(block.Translation),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            },
        };

        plate.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = plate.DesiredSize;
        var left = original.X / scale + (width - size.Width) / 2;
        Canvas.SetLeft(plate, Math.Max(0, Math.Min(left, availableWidth - size.Width)));
        Canvas.SetTop(plate, original.Y / scale + (height - size.Height) / 2);
        return plate;
    }

    private static int LineCount(FormattedText text) =>
        (int)Math.Round(text.Height / (text.Baseline / Font.Baseline * Font.LineSpacing));
}
