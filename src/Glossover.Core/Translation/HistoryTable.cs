using System.Globalization;
using System.Text;

namespace Glossover.Core.Translation;

/// <summary>Turns translations into files for other programs, from the oldest.</summary>
public static class HistoryTable
{
    /// <summary>For spreadsheets. The app can also import it as a glossary.</summary>
    /// <param name="entries">Translations from the newest.</param>
    /// <param name="separator">Spreadsheets expect the separator of the system.</param>
    public static string ToCsv(IEnumerable<HistoryEntry> entries, char separator = ',')
    {
        var text = new StringBuilder().AppendRow(separator, "source", "target", "time");
        foreach (var (source, translation, time) in entries.Reverse())
            text.AppendRow(separator, source, translation, time.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        return text.ToString();
    }

    /// <summary>
    /// For Anki: the original on the front of a card and the translation on the back. Without the first
    /// lines Anki would guess the separator, and a semicolon in a dialogue would be enough to mislead it.
    /// </summary>
    public static string ToAnki(IEnumerable<HistoryEntry> entries)
    {
        var text = new StringBuilder("#separator:tab\r\n#html:false\r\n");
        foreach (var (source, translation, _) in entries.Reverse()) text.AppendRow('\t', source, translation);
        return text.ToString();
    }
}
