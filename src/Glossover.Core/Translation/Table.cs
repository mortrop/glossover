using System.Text;

namespace Glossover.Core.Translation;

/// <summary>Writes rows of a CSV file.</summary>
internal static class Table
{
    public static StringBuilder AppendRow(this StringBuilder text, char separator, params ReadOnlySpan<string> cells)
    {
        for (var i = 0; i < cells.Length; i++)
        {
            if (i > 0) text.Append(separator);
            text.Append(Quote(cells[i], separator));
        }

        return text.Append("\r\n");
    }

    // Anki takes a line that starts with # for a comment
    private static string Quote(string text, char separator) =>
        text.StartsWith('#') || text.AsSpan().ContainsAny(['"', '\r', '\n', separator])
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
}
