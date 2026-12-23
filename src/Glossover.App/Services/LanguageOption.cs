using System.Globalization;

namespace Glossover.App.Services;

/// <summary>A language to choose from a list, under its own name.</summary>
public sealed record LanguageOption(string Code, string Name)
{
    public static LanguageOption FromCode(string code) => new(code, NameOf(code));

    private static string NameOf(string code)
    {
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
