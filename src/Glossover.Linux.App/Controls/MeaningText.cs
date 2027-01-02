using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Glossover.Core.Translation;
using Glossover.Services;

namespace Glossover.Linux.App.Controls;

/// <summary>Finds what a part of a translated text means. Null when there is nothing to say.</summary>
public delegate Task<WordMeaning?> ExplainPart(
    string text, int start, int length, CancellationToken cancellationToken);

/// <summary>A line with a word and its meanings.</summary>
public sealed class MeaningText : TextBlock
{
    private const string Arrow = "  →  ";

    private CancellationTokenSource _work = new();

    /// <summary>The colour of the meaning that fits the text.</summary>
    public static readonly StyledProperty<IBrush?> AccentProperty =
        AvaloniaProperty.Register<MeaningText, IBrush?>(nameof(Accent));

    public IBrush? Accent
    {
        get => GetValue(AccentProperty);
        set => SetValue(AccentProperty, value);
    }

    protected override Type StyleKeyOverride => typeof(TextBlock);

    /// <summary>Returns the place of the letter under the pointer, or -1.</summary>
    public static int LetterAt(TextLayout layout, Point point)
    {
        var hit = layout.HitTestPoint(point);
        return hit.IsInside ? hit.CharacterHit.FirstCharacterIndex : -1;
    }

    /// <summary>Shows something else, also when a meaning is still being looked for.</summary>
    public void Reset(string text)
    {
        _work.Cancel();
        Show(text);
    }

    /// <summary>Shows what a part of a text means.</summary>
    /// <returns>Null when nothing was found, or when the user has already asked about something else.</returns>
    public async Task<WordMeaning?> ExplainAsync(ExplainPart explain, string text, int start, int length)
    {
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        var word = text.Substring(start, length);
        Show(word + Arrow);
        try
        {
            var meaning = await explain(text, start, length, token);
            if (token.IsCancellationRequested) return null;
            if (meaning is null) Show(Strings.NoMeaning);
            else Show(word + Arrow, meaning);
            return meaning;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception)
        {
            if (!token.IsCancellationRequested) Show(Strings.Failed);
        }

        return null;
    }

    private void Show(string text, WordMeaning? meaning = null)
    {
        Inlines!.Clear();
        Inlines.Add(new Run(text));
        if (meaning is null) return;
        Inlines.Add(new Run(meaning.InText ?? meaning.Alone) { Foreground = Accent });
        if (meaning is { InText: not null, Alone: not null }) Inlines.Add(new Run("  ·  " + meaning.Alone));
    }
}
