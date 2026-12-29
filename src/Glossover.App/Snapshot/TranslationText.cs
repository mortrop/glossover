using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Services;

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
    private const double MinColumnFont = 12;
    private const double NarrowLine = 1.1;

    private static readonly Thickness WidePadding = new(12, 4, 12, 4);
    private static readonly Thickness NarrowPadding = new(6, 0, 6, 0);
    private const double MinPlateLimit = 320;

    private static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");

    /// <param name="block">What to draw.</param>
    /// <param name="room">The cover must not be higher, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="look">What the user has chosen.</param>
    public static FrameworkElement Create(
        TranslatedBlock block, PixelRect room, double lineRoom, double scale, TextLook look)
    {
        var original = block.Source.Bounds;
        double width = block.Area.Width / scale, height = original.Height / scale;
        // Found areas start a little before the first letter
        var padding = block.Source.LineHeight / scale * PaddingToLineHeight;
        var textWidth = width - 2 * padding;
        var isLabel = block.Source.IsLabel;
        var originalLine = block.Source.LineStep / scale;
        var lineHeight = originalLine;

        // A label stays at the edge where it was, so that a menu is still even. A paragraph
        // starts where its language does.
        var direction = TextDirection.Of(block.Translation);
        var startsAtOriginalEdge = !isLabel || direction == TextDirection.Of(block.Source.Text);

        var weight = block.Source.IsBold ? FontWeights.Bold : FontWeights.Normal;
        var face = new Typeface(Font, FontStyles.Normal, weight, FontStretches.Normal);
        var text = new FormattedText(
            block.Translation, CultureInfo.CurrentUICulture, direction, face, 10, Brushes.Black, pixelsPerDip: scale);
        double roomTop = room.Y / scale, roomHeight = room.Height / scale;
        double normal = block.FontSize / scale, largest = normal * look.Size;

        // Larger letters need higher lines and also more of them
        var textHeight = Math.Max(height, Math.Min(roomHeight, height * look.Size * look.Size));
        if (isLabel) largest = Math.Min(largest, lineRoom / scale / NarrowLine);
        var size = largest;
        var isColumn = block.Source.IsVertical;
        var smallest = isColumn ? Math.Min(MinColumnFont, largest) : Math.Min(normal, largest) * MinShrink;
        for (; size > smallest; size -= 0.5)
        {
            if (!isLabel) lineHeight = size > normal ? originalLine * size / normal : Math.Min(lineHeight, originalLine);
            text.SetFontSize(size);
            text.MaxTextWidth = isLabel ? 0 : textWidth;
            if (isLabel ? text.WidthIncludingTrailingWhitespace <= textWidth : FitsHeight() && (!isColumn || LongestWord() < textWidth)) break;
            if (!isLabel) lineHeight = Math.Min(lineHeight, size * 1.5);
        }

        text.SetFontSize(size);

        // A column can be narrower than one word, so in the end its translation takes some place beside it
        if (isColumn)
        {
            for (var most = room.Width / scale; width < most && (!FitsHeight() || LongestWord() >= textWidth);)
            {
                width = Math.Min(most, width + size);
                textWidth = width - 2 * padding;
                text.MaxTextWidth = textWidth;
            }
        }

        bool FitsHeight() => LineCount(text) * lineHeight <= textHeight + 1;
        double LongestWord() => text.MinWidth + 1;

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
            if (lines * lineHeight <= textHeight + 1) lineHeight = Math.Min(lineHeight, textHeight / lines);
            height = Math.Min(textHeight, Math.Max(height, lines * lineHeight));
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
        var cover = new Grid
        {
            Width = Math.Min(width, Math.Max(original.Width / scale, needed)),
            Height = coverHeight,
        };
        Border Cover() => new() { Background = colors.Background.ToBrush(), CornerRadius = new CornerRadius(Corner) };

        // Beside a column only the lines of the translation are covered, and not the outline of the bubble
        var isWider = isColumn && width > block.Area.Width / scale;
        if (isWider)
        {
            var column = Cover();
            column.Width = block.Area.Width / scale;
            cover.Children.Add(column);
        }

        var background = Cover();
        background.Child = label;
        background.VerticalAlignment = isWider ? VerticalAlignment.Center : VerticalAlignment.Stretch;
        cover.Children.Add(background);
        var left = isColumn
            ? KeepIn((block.Area.X + block.Area.Right) / scale / 2 - width / 2, width, room.X / scale, room.Width / scale)
            : original.X / scale;
        if (TextDirection.Of(block.Source.Text) == FlowDirection.RightToLeft) left = original.Right / scale - cover.Width;
        Canvas.SetLeft(cover, left);
        Canvas.SetTop(cover, KeepIn(original.Y / scale - (coverHeight - original.Height / scale) / 2, coverHeight, roomTop, roomHeight));
        return cover;
    }

    /// <summary>How much wider than the original a plate may be on each side, in WPF units.</summary>
    public static double PlateGrowth(double width) => Math.Max(width * 1.5, MinPlateLimit) - width;

    /// <summary>
    /// Draws a translation on a plate. Used over moving pictures, where a cover in
    /// the colour of the background would never fit.
    /// </summary>
    /// <param name="block">What to draw.</param>
    /// <param name="room">The plate must not be larger, in physical pixels.</param>
    /// <param name="lineRoom">The most space that one line should take, in physical pixels.</param>
    /// <param name="scale">Physical pixels per WPF unit.</param>
    /// <param name="look">What the user has chosen.</param>
    /// <param name="isInColumn">Whether other texts above or below start at the same edge.</param>
    public static FrameworkElement CreatePlate(
        TranslatedBlock block, PixelRect room, double lineRoom, double scale, TextLook look, bool isInColumn)
    {
        var original = block.Source.Bounds.Intersect(room);
        double width = original.Width / scale, height = original.Height / scale;
        double roomWidth = room.Width / scale, roomHeight = room.Height / scale;
        var direction = TextDirection.Of(block.Translation);
        var isCentered = block.Source.IsLabel ? !isInColumn : block.Source.CanBeCentered;

        // The letters begin where the original ones did, if both languages begin on the left
        var keepsEdge = !isCentered && direction == FlowDirection.LeftToRight
            && TextDirection.Of(block.Source.Text) == FlowDirection.LeftToRight;
        var text = new TextBlock
        {
            Text = block.Translation,
            FontFamily = Font,
            FontWeight = FontWeights.SemiBold,
            Foreground = look.OverPicture.Text.ToBrush(),
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FlowDirection = direction,
            TextAlignment = isCentered ? TextAlignment.Center : TextAlignment.Left,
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
            text.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
            text.LineHeight = Math.Ceiling(text.FontSize * (padding.Top > 0 ? Font.LineSpacing : NarrowLine));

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
