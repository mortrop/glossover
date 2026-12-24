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
    private const double MinCrowdedFont = 9;
    private const double NarrowLine = 1.1;

    private static readonly Thickness WidePadding = new(12, 4, 12, 4);
    private static readonly Thickness NarrowPadding = new(6, 0, 6, 0);
    private const double MinPlateLimit = 320;

    private static readonly Brush PlateBrush = new Rgb(20, 20, 24).ToBrush();
    private static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");

    /// <param name="block">What to draw.</param>
    /// <param name="room">The cover must not be higher, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    public static FrameworkElement Create(TranslatedBlock block, PixelRect room, double lineRoom, double scale)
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
            block.Translation, CultureInfo.CurrentUICulture, direction, face, 10, Brushes.Black, pixelsPerDip: scale);
        var largest = block.FontSize / scale;
        double roomTop = room.Y / scale, roomHeight = room.Height / scale;
        if (isLabel) largest = Math.Min(largest, lineRoom / scale / NarrowLine);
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
        var coverHeight = Math.Min(roomHeight, Math.Max(height, size * Font.LineSpacing));
        if (isLabel)
        {
            // Between close neighbours the empty space of the font sticks out of the cover
            var extra = Math.Min(0, (coverHeight - size * Font.LineSpacing) / 2);
            label.Margin = new Thickness(padding, extra, padding, extra);
        }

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
        Canvas.SetLeft(cover, left);
        Canvas.SetTop(cover, KeepIn(original.Y / scale - (coverHeight - height) / 2, coverHeight, roomTop, roomHeight));
        return cover;
    }

    /// <summary>How much wider than the original a plate may be on each side, in WPF units.</summary>
    public static double PlateGrowth(double width) => Math.Max(width * 1.5, MinPlateLimit) - width;

    /// <summary>
    /// Draws a translation on a dark plate. Used over moving pictures, where a cover in
    /// the colour of the background would never fit.
    /// </summary>
    /// <param name="block">What to draw.</param>
    /// <param name="room">The plate must not be larger, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="isInColumn">Whether other texts above or below start at the same edge.</param>
    public static FrameworkElement CreatePlate(
        TranslatedBlock block, PixelRect room, double lineRoom, double scale, bool isInColumn)
    {
        var original = block.Source.Bounds.Intersect(room);
        double width = original.Width / scale, height = original.Height / scale;
        double roomWidth = room.Width / scale, roomHeight = room.Height / scale;
        var direction = TextDirection.Of(block.Translation);
        var isCentered = block.Source.Lines.Count == 1 ? !isInColumn : block.Source.CanBeCentered;

        // The letters begin where the original ones did, if both languages begin on the left
        var keepsEdge = !isCentered && direction == FlowDirection.LeftToRight
            && TextDirection.Of(block.Source.Text) == FlowDirection.LeftToRight;
        var text = new TextBlock
        {
            Text = block.Translation,
            FontFamily = Font,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FlowDirection = direction,
            TextAlignment = isCentered ? TextAlignment.Center : TextAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var plate = new Border
        {
            Background = PlateBrush,
            MinHeight = height,
            MaxWidth = Math.Min(roomWidth, width + PlateGrowth(width)),
            Child = text,
        };

        // Between close neighbours first the edges become thinner, then the letters smaller
        var preferred = Math.Floor(Math.Min(Math.Max(MinPlateFont, block.FontSize / scale), lineRoom / scale / NarrowLine));
        var smallest = Math.Min(MinCrowdedFont, preferred);
        for (var size = preferred; ; size = Math.Max(smallest, size - 1))
        {
            text.FontSize = size;
            if ((!isInColumn && Fits(WidePadding, PlateCorner)) || Fits(NarrowPadding, Corner)) break;
            if (size > smallest) continue;
            plate.MaxHeight = Math.Max(roomHeight, height);
            Fits(NarrowPadding, Corner);
            break;
        }

        bool Fits(Thickness padding, double corner)
        {
            plate.Padding = padding;
            plate.MinWidth = Math.Min(plate.MaxWidth, keepsEdge ? width + padding.Left : width);
            plate.CornerRadius = new CornerRadius(corner);

            // Letters do not need all the space that the font leaves above and below them
            text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            text.LineHeight = Math.Ceiling(text.FontSize * (padding.Top > 0 ? Font.LineSpacing : NarrowLine));
            plate.Measure(new Size(roomWidth, double.PositiveInfinity));
            return plate.DesiredSize.Height <= roomHeight + 0.5
                && LongestWord(text) + padding.Left + padding.Right <= plate.MaxWidth;
        }

        double needed = plate.DesiredSize.Width, x = original.X / scale;
        var left = keepsEdge ? x - plate.Padding.Left : x + (width - needed) / 2;
        var top = original.Y / scale + (height - plate.DesiredSize.Height) / 2;
        Canvas.SetLeft(plate, KeepIn(left, needed, room.X / scale, roomWidth));
        Canvas.SetTop(plate, KeepIn(top, plate.DesiredSize.Height, room.Y / scale, roomHeight));
        return plate;
    }

    // Words must not be broken in the middle
    private static double LongestWord(TextBlock text) => new FormattedText(
        text.Text, CultureInfo.CurrentUICulture, text.FlowDirection,
        new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch),
        text.FontSize, text.Foreground, pixelsPerDip: 1).MinWidth;

    private static double KeepIn(double start, double length, double roomStart, double roomLength) =>
        Math.Max(roomStart, Math.Min(start, roomStart + roomLength - length));

    private static int LineCount(FormattedText text) =>
        (int)Math.Round(text.Height / (text.Baseline / Font.Baseline * Font.LineSpacing));
}
