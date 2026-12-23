using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glossover.App.Controls;
using Glossover.Core.Overlay;

namespace Glossover.App.Snapshot;

/// <summary>Draws one translation in the place, size and colours of the original.</summary>
internal static class TranslationText
{
    private const double PaddingToLineHeight = 0.13;
    private const double MinShrink = 0.6;
    private const double Corner = 3;

    private static readonly FontFamily Font = new("Segoe UI Variable Text, Segoe UI");
    private static readonly Typeface Face =
        new(Font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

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

        var text = new FormattedText(
            block.Translation, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Face, 10, Brushes.Black, pixelsPerDip);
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
            Foreground = block.Colors.Text.ToBrush(),
            TextWrapping = isLabel ? TextWrapping.NoWrap : TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextAlignment = block.Source.IsCentered ? TextAlignment.Center : TextAlignment.Left,
            VerticalAlignment = isLabel || block.Source.IsCentered ? VerticalAlignment.Center : VerticalAlignment.Top,
            Margin = new Thickness(padding, 0, padding, 0),
        };
        if (!isLabel)
        {
            label.LineHeight = lineHeight;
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
        Canvas.SetLeft(cover, (offsetX + original.X) / scale);
        Canvas.SetTop(cover, (offsetY + original.Y) / scale - (coverHeight - height) / 2);
        return cover;
    }

    private static int LineCount(FormattedText text) =>
        (int)Math.Round(text.Height / (text.Baseline / Face.FontFamily.Baseline * Face.FontFamily.LineSpacing));
}
