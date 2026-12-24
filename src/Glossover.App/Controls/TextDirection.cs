using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Glossover.Core.Text;

namespace Glossover.App.Controls;

/// <summary>Gives a text the direction of its language, so that punctuation ends up on the right side.</summary>
public sealed class TextDirection : IValueConverter
{
    public static TextDirection Converter { get; } = new();

    public static FlowDirection Of(string text) =>
        ReadingDirection.IsRightToLeft(text) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Of(value as string ?? "");

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
