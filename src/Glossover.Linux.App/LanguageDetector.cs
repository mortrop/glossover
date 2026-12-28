using Panlingo.LanguageIdentification.CLD3;

namespace Glossover.Linux.App;

/// <summary>Recognises the language of a text with the small neural network of Chrome.</summary>
public static class LanguageDetector
{
    private const int LongestText = 2000;
    private const int Candidates = 3;

    // The network is not safe to use on many threads at once
    private static readonly Lock Gate = new();
    private static CLD3Detector? _detector;

    /// <summary>Returns codes such as "en", the most likely first. Empty when the text is not clear enough.</summary>
    public static IReadOnlyList<string> Detect(string text)
    {
        if (!text.Any(char.IsLetter) || !CLD3Detector.IsSupported()) return [];
        lock (Gate)
        {
            _detector ??= new CLD3Detector(minNumBytes: 0, maxNumBytes: LongestText);
            return [.. _detector.PredictLanguages(text, Candidates)
                .Where(found => found.IsReliable)
                .Select(found => ToCode(found.Language))
                .Distinct()];
        }
    }

    private static string ToCode(string language) => language switch
    {
        "zh-Hant" => "zh_hant",

        // One model translates all three
        "bs" or "hr" or "sr" => "hbs",

        // Some languages are also known in Latin script, such as "ru-Latn"
        _ => language.Split('-')[0],
    };
}
