using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Glossover.Core.Overlay;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Snapshot;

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
    private const double MinPlateLimit = 320;

    private static readonly Thickness WidePadding = new(12, 4, 12, 4);
    private static readonly Thickness NarrowPadding = new(6, 0, 6, 0);
    private static readonly FontFamily Font = FontFamily.Default;
    private static readonly Lazy<double> LineSpacing = new(MeasureLineSpacing);

    /// <param name="block">What to draw.</param>
    /// <param name="room">The cover must not be higher, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per unit of the interface.</param>
    /// <param name="look">What the user has chosen.</param>
    public static Control Create(
        TranslatedBlock block, PixelRect room, double lineRoom, double scale, TextLook look)
    {
        var original = block.Source.Bounds;
        double width = block.Area.Width / scale, height = original.Height / scale;
        // Found areas start a little before the first letter
        var padding = block.Source.LineHeight / scale * PaddingToLineHeight;
        var textWidth = width - 2 * padding;
        var isLabel = block.Source.Lines.Count == 1;
        var originalLine = isLabel
            ? height
            : (original.Height - block.Source.LineHeight) / (block.Source.Lines.Count - 1) / scale;
        var lineHeight = originalLine;

        // A label stays at the edge where it was, so that a menu is still even. A paragraph
        // starts where its language does.
        var direction = TextDirection.Of(block.Translation);
        var startsAtOriginalEdge = !isLabel || direction == TextDirection.Of(block.Source.Text);

        var weight = block.Source.IsBold ? FontWeight.Bold : FontWeight.Normal;
        TextLayout Arrange(double size) => new(
            block.Translation, new Typeface(Font, weight: weight), size, null, flowDirection: direction,
            textWrapping: isLabel ? TextWrapping.NoWrap : TextWrapping.Wrap,
            maxWidth: isLabel ? double.PositiveInfinity : Math.Max(1, textWidth));
        double roomTop = room.Y / scale, roomHeight = room.Height / scale;
        double normal = block.FontSize / scale, largest = normal * look.Size;

        // Larger letters need higher lines and also more of them
        var textHeight = Math.Max(height, Math.Min(roomHeight, height * look.Size * look.Size));
        if (isLabel) largest = Math.Min(largest, lineRoom / scale / NarrowLine);
        var size = largest;
        var text = Arrange(size);
        for (var smallest = Math.Min(normal, largest) * MinShrink; size > smallest;)
        {
            if (!isLabel) lineHeight = size > normal ? originalLine * size / normal : Math.Min(lineHeight, originalLine);
            if (isLabel ? text.WidthIncludingTrailingWhitespace <= textWidth : text.TextLines.Count * lineHeight <= textHeight + 1) break;
            if (!isLabel) lineHeight = Math.Min(lineHeight, size * 1.5);
            size -= 0.5;
            text.Dispose();
            text = Arrange(size);
        }

        var (textNeeds, lines) = (text.WidthIncludingTrailingWhitespace, text.TextLines.Count);
        text.Dispose();
        var colors = look.Over(block.Colors);
        var label = new TextBlock
        {
            Text = block.Translation,
            FontFamily = Font,
            FontSize = size,
            FontWeight = weight,
            Foreground = colors.Text.ToBrush(),
            TextWrapping = isLabel ? TextWrapping.NoWrap : TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FlowDirection = direction,
            TextAlignment = block.Source.IsCentered ? TextAlignment.Center
                : startsAtOriginalEdge ? TextAlignment.Start
                : TextAlignment.End,
            VerticalAlignment = isLabel || block.Source.IsCentered ? VerticalAlignment.Center : VerticalAlignment.Top,
            Margin = new Thickness(padding, 0, padding, 0),
        };
        if (!isLabel)
        {
            // The last line has to fit completely, or everything after the line before it is cut.
            // Whole pixels, because the height of the text is rounded too.
            if (lines * lineHeight <= textHeight + 1) lineHeight = Math.Min(lineHeight, textHeight / lines);
            height = Math.Min(textHeight, Math.Max(height, lines * lineHeight));
            label.LineHeight = Math.Floor(lineHeight * scale) / scale;
        }

        // Letters like "g" need room even if the original had none of them
        var coverHeight = Math.Min(roomHeight, Math.Max(height, size * LineSpacing.Value));
        if (isLabel)
        {
            // Between close neighbours the empty space of the font sticks out of the cover
            var extra = Math.Min(0, (coverHeight - size * LineSpacing.Value) / 2);
            label.Margin = new Thickness(padding, extra, padding, extra);
        }

        var needed = isLabel ? textNeeds + 2 * padding + 1 : width;
        var cover = new Border
        {
            Background = colors.Background.ToBrush(),
            CornerRadius = new CornerRadius(Corner),
            Width = Math.Min(width, Math.Max(original.Width / scale, needed)),
            Height = coverHeight,
            Child = label,
        };
        var left = original.X / scale;
        if (TextDirection.Of(block.Source.Text) == FlowDirection.RightToLeft) left = original.Right / scale - cover.Width;
        Canvas.SetLeft(cover, left);
        Canvas.SetTop(cover, KeepIn(original.Y / scale - (coverHeight - original.Height / scale) / 2, coverHeight, roomTop, roomHeight));
        return cover;
    }

    /// <summary>How much wider than the original a plate may be on each side, in units of the interface.</summary>
    public static double PlateGrowth(double width) => Math.Max(width * 1.5, MinPlateLimit) - width;

    /// <summary>
    /// Draws a translation on a plate. Used over moving pictures, where a cover in
    /// the colour of the background would never fit.
    /// </summary>
    /// <param name="block">What to draw.</param>
    /// <param name="room">The plate must not be larger, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per unit of the interface.</param>
    /// <param name="look">What the user has chosen.</param>
    /// <param name="isInColumn">Whether other texts above or below start at the same edge.</param>
    public static Control CreatePlate(
        TranslatedBlock block, PixelRect room, double lineRoom, double scale, TextLook look, bool isInColumn)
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
            FontWeight = FontWeight.SemiBold,
            Foreground = look.OverPicture.Text.ToBrush(),
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FlowDirection = direction,
            TextAlignment = isCentered ? TextAlignment.Center : TextAlignment.Start,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var plate = new Border
        {
            Background = look.OverPicture.Background.ToBrush(),
            MinHeight = height,
            MaxWidth = Math.Min(roomWidth, width + PlateGrowth(width)),
            Child = text,
        };

        // Between close neighbours first the edges become thinner, then the letters smaller
        var preferred = Math.Floor(Math.Min(Math.Max(MinPlateFont, block.FontSize / scale) * look.Size, lineRoom / scale / NarrowLine));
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
            text.LineHeight = Math.Ceiling(text.FontSize * (padding.Top > 0 ? LineSpacing.Value : NarrowLine));

            // The plate does not notice a change of the text before it is in a window
            plate.InvalidateMeasure();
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

    // Words must not be broken in the middle. In a very narrow place every line holds one of them.
    private static double LongestWord(TextBlock text)
    {
        using var words = new TextLayout(
            text.Text, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight), text.FontSize, null,
            textWrapping: TextWrapping.WrapWithOverflow, flowDirection: text.FlowDirection, maxWidth: 1);
        return words.TextLines.Max(line => line.Width);
    }

    private static double KeepIn(double start, double length, double roomStart, double roomLength) =>
        Math.Max(roomStart, Math.Min(start, roomStart + roomLength - length));

    // Height of a line compared with the size of the letters
    private static double MeasureLineSpacing()
    {
        const double size = 100;
        using var line = new TextLayout("Ag", new Typeface(Font), size, null);
        return line.Height / size;
    }
}
