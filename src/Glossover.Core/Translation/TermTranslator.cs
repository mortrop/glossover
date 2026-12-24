using System.Text.RegularExpressions;

namespace Glossover.Core.Translation;

/// <summary>
/// Makes the engine use the user's terms inside sentences. The models copy words that they
/// do not know, so the chosen translation is put into the source text. They often inflect
/// it correctly too. When it gets lost, the sentence is translated again with a code in
/// its place, and the code is replaced afterwards.
/// </summary>
public sealed class TermTranslator : ITranslator
{
    // Endings change with grammar, so only the beginning of a word is compared
    private const double Stem = 0.6;
    private const int ShortestStem = 3;

    private readonly ITranslator _engine;
    private readonly Dictionary<string, string> _targets;
    private readonly Regex? _pattern;

    public TermTranslator(ITranslator engine, Glossary glossary)
    {
        _engine = engine;
        _targets = glossary.Terms.ToDictionary(
            term => term.Source, term => term.Target, StringComparer.OrdinalIgnoreCase);
        if (_targets.Count == 0) return;

        // Longer terms first, so that "Stamina Potion" wins over "Potion"
        var terms = glossary.Terms.Select(term => term.Source).OrderByDescending(source => source.Length);
        _pattern = new Regex(string.Join('|', terms.Select(ToPattern)), RegexOptions.CultureInvariant);
    }

    public int BatchSize => _engine.BatchSize;

    public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (_pattern is null) return _engine.Translate(texts, cancellationToken);

        var used = texts.Select(FindTargets).ToList();
        var results = _engine.Translate([.. texts.Select(Insert)], cancellationToken).ToArray();

        var lost = Enumerable.Range(0, texts.Count)
            .Where(i => !used[i].All(target => Mentions(results[i], target)))
            .ToList();
        if (lost.Count == 0) return results;

        var coded = _engine.Translate([.. lost.Select(i => InsertCodes(texts[i]))], cancellationToken);
        for (var i = 0; i < lost.Count; i++)
        {
            if (Decode(texts[lost[i]], coded[i], used[lost[i]]) is { } decoded) results[lost[i]] = decoded;
        }

        return results;
    }

    public void Dispose() => _engine.Dispose();

    private static string ToPattern(string source)
    {
        var pattern = Regex.Escape(source);

        // "US" is not "us"
        var isAbbreviation = source.Length > 1 && source.All(char.IsUpper);
        if (!isAbbreviation) pattern = $"(?i:{pattern})";
        if (HasSpaces(source[0])) pattern = @"(?<![\p{L}\p{N}])" + pattern;
        if (HasSpaces(source[^1])) pattern += @"(?![\p{L}\p{N}])";
        return pattern;
    }

    // Chinese, Japanese and Thai do not separate words
    private static bool HasSpaces(char letter) =>
        char.IsLetterOrDigit(letter) && letter is < '\u0e00' or > '\u0e7f' and < '\u2e80' or >= '\uac00' and <= '\ud7af';

    private static bool Mentions(string translation, string target) =>
        target.Split(' ').All(word =>
        {
            var stem = word[..Math.Min(word.Length, Math.Max(ShortestStem, (int)Math.Ceiling(word.Length * Stem)))];
            return translation.Contains(stem, StringComparison.OrdinalIgnoreCase);
        });

    // Unlike other codes that were tried, X and a number is never translated
    private static string CodeOf(int index, string text)
    {
        var number = 7 + index;
        while (text.Contains($"X{number}")) number += 10;
        return $"X{number}";
    }

    private static string? Decode(string text, string translation, List<string> targets)
    {
        // From the last one, because X1 is also the beginning of X10
        for (var i = targets.Count - 1; i >= 0; i--)
        {
            var code = CodeOf(i, text);
            if (!translation.Contains(code)) return null;
            translation = translation.Replace(code, targets[i]);
        }

        return translation;
    }

    private List<string> FindTargets(string text) =>
        [.. _pattern!.Matches(text).Select(match => TargetOf(match))];

    private string Insert(string text) => _pattern!.Replace(text, TargetOf);

    private string InsertCodes(string text)
    {
        var index = 0;
        return _pattern!.Replace(text, _ => CodeOf(index++, text));
    }

    private string TargetOf(Match match)
    {
        var target = _targets[match.Value];
        var startsSentence = match.Index == 0 && char.IsUpper(match.Value[0]);
        return startsSentence ? char.ToUpperInvariant(target[0]) + target[1..] : target;
    }
}
