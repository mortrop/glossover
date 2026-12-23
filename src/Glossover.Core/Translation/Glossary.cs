using System.Text;

namespace Glossover.Core.Translation;

/// <summary>A word or a name with the translation chosen by the user.</summary>
public sealed record Term(string Source, string Target);

/// <summary>The user's own terms for one pair of languages. Letter case does not matter.</summary>
public sealed class Glossary
{
    public static readonly Glossary Empty = new([]);

    private static readonly Term Header = new("source", "target");

    public Glossary(IEnumerable<Term> terms)
    {
        var unique = new Dictionary<string, Term>(StringComparer.OrdinalIgnoreCase);
        foreach (var term in terms)
        {
            var (source, target) = (Clean(term.Source), Clean(term.Target));
            if (source.Length > 0 && target.Length > 0) unique[source] = new Term(source, target);
        }

        Terms = [.. unique.Values.OrderBy(term => term.Source, StringComparer.CurrentCultureIgnoreCase)];
    }

    public IReadOnlyList<Term> Terms { get; }

    /// <summary>
    /// Reads a table with the source in the first column and the target in the second one.
    /// The columns may be separated with commas, semicolons or tabs.
    /// </summary>
    public static Glossary Parse(string csv)
    {
        var firstLine = csv.AsSpan(0, Math.Max(0, csv.AsSpan().TrimStart("\r\n").IndexOfAny('\r', '\n')));
        if (firstLine.IsEmpty) firstLine = csv;
        var separator = firstLine.Contains('\t') ? '\t' : firstLine.Contains(';') ? ';' : ',';
        return new Glossary(ReadRows(csv.TrimStart('\ufeff'), separator)
            .Where(row => row.Count >= 2)
            .Select(row => new Term(Clean(row[0]), Clean(row[1])))
            .Where((term, index) => index > 0 || term != Header));
    }

    public string ToCsv(char separator = ',')
    {
        var text = new StringBuilder();
        foreach (var (source, target) in Terms.Prepend(Header))
            text.Append(Quote(source, separator)).Append(separator).Append(Quote(target, separator)).Append("\r\n");
        return text.ToString();
    }

    /// <summary>Adds terms. They replace earlier ones with the same source.</summary>
    public Glossary With(IEnumerable<Term> terms) => new(Terms.Concat(terms));

    public Glossary Without(Term term) => new(Terms.Where(other => other != term));

    // Text from the screen has single spaces only
    private static string Clean(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string Quote(string text, char separator) =>
        text.Contains(separator) || text.Contains('"') ? $"\"{text.Replace("\"", "\"\"")}\"" : text;

    private static IEnumerable<List<string>> ReadRows(string csv, char separator)
    {
        List<string> row = [];
        var cell = new StringBuilder();
        var isQuoted = false;
        for (var i = 0; i < csv.Length; i++)
        {
            var letter = csv[i];
            if (isQuoted)
            {
                if (letter != '"') cell.Append(letter);
                else if (i + 1 < csv.Length && csv[i + 1] == '"') cell.Append(csv[i++]);
                else isQuoted = false;
            }
            else if (letter == '"' && cell.Length == 0)
            {
                isQuoted = true;
            }
            else if (letter == separator || letter == '\n')
            {
                row.Add(cell.ToString());
                cell.Clear();
                if (letter == separator) continue;
                yield return row;
                row = [];
            }
            else
            {
                cell.Append(letter);
            }
        }

        row.Add(cell.ToString());
        yield return row;
    }
}
