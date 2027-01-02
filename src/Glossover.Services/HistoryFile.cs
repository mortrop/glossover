using System.Globalization;
using System.Text;
using Glossover.Core.Translation;

namespace Glossover.Services;

/// <summary>Saves translations to a file, only when the user asks for it.</summary>
public static class HistoryFile
{
    public const string AnkiExtension = ".txt";

    /// <param name="path">Where to save them.</param>
    /// <param name="entries">Translations from the newest.</param>
    /// <param name="isForAnki">Whether to make cards for Anki and not a table.</param>
    public static void Write(string path, IEnumerable<HistoryEntry> entries, bool isForAnki) => File.WriteAllText(
        path,
        isForAnki ? HistoryTable.ToAnki(entries) : HistoryTable.ToCsv(entries, SystemSeparator),
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: !isForAnki));

    /// <summary>What spreadsheets on this computer expect between columns.</summary>
    public static char SystemSeparator => CultureInfo.CurrentCulture.TextInfo.ListSeparator is ";" ? ';' : ',';
}
