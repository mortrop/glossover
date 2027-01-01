using Avalonia.Data.Converters;
using Avalonia.Media;
using Glossover.Core.Text;

namespace Glossover.Linux.App.Controls;

/// <summary>Gives a text the direction of its language, so that punctuation ends up on the right side.</summary>
public static class TextDirection
{
    public static FuncValueConverter<string?, FlowDirection> Converter { get; } = new(text => Of(text ?? ""));

    public static FlowDirection Of(string text) =>
        ReadingDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
}
