using Glossover.Core.Imaging;
using Glossover.Core.Overlay;

namespace Glossover.App.Services;

public enum LookColors
{
    /// <summary>The colours of the original text.</summary>
    Original,

    LightOnDark,

    DarkOnLight,
}

/// <summary>How translations look over the original.</summary>
/// <param name="Size">Size of the letters compared with the original ones, at least 1.</param>
/// <param name="Colors">Colours of the letters and of what lies under them.</param>
public sealed record TextLook(double Size, LookColors Colors)
{
    public static readonly TextLook Original = new(1, LookColors.Original);

    private static readonly TextColors LightOnDark = new(Background: new Rgb(20, 20, 24), Text: new Rgb(255, 255, 255));
    private static readonly TextColors DarkOnLight = new(Background: new Rgb(246, 246, 248), Text: new Rgb(24, 24, 28));

    /// <summary>Colours over a plain background.</summary>
    public TextColors Over(TextColors original) => Colors switch
    {
        LookColors.LightOnDark => LightOnDark,
        LookColors.DarkOnLight => DarkOnLight,
        _ => original,
    };

    /// <summary>Colours over a picture, where the original ones would be hard to read.</summary>
    public TextColors OverPicture => Colors == LookColors.DarkOnLight ? DarkOnLight : LightOnDark;
}
