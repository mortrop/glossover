using System.Globalization;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;

namespace Glossover.App.Services;

/// <summary>A language to choose from a list, under its own name.</summary>
public sealed record LanguageOption(string Code, string Name)
{
    /// <summary>Languages that can be read from the screen. Detection comes first.</summary>
    public static IReadOnlyList<LanguageOption> Sources =>
        [FromCode(TranslationService.Detect), .. Sort(TranslationCatalog.Default.SourceLanguages.Where(PaddleModels.CanRead))];

    public static IReadOnlyList<LanguageOption> Targets => [.. Sort(TranslationCatalog.Default.TargetLanguages)];

    /// <summary>Languages of the app itself.</summary>
    public static IReadOnlyList<LanguageOption> Interface => [.. Sort(Strings.Languages)];

    public static LanguageOption FromCode(string code) => new(code, NameOf(code));

    private static IEnumerable<LanguageOption> Sort(IEnumerable<string> codes) =>
        codes.Select(FromCode).OrderBy(language => language.Name, StringComparer.CurrentCulture);

    private static string NameOf(string code)
    {
        if (code == TranslationService.Detect) return Strings.DetectLanguage;
        if (code == "hbs") return "Srpskohrvatski";
        try
        {
            var name = CultureInfo.GetCultureInfo(code.Replace('_', '-')).NativeName;
            return char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..];
        }
        catch (CultureNotFoundException)
        {
            return code;
        }
    }
}
