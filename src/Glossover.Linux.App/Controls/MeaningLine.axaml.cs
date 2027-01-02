using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Glossover.Core.Translation;
using Glossover.Services;

namespace Glossover.Linux.App.Controls;

/// <summary>A line with a word, its meanings and a button that reads it aloud.</summary>
public sealed partial class MeaningLine : UserControl
{
    private const string Arrow = "  →  ";

    private CancellationTokenSource _work = new();
    private string _original = "";

    public MeaningLine() => InitializeComponent();

    public IWordHelp? Help { get; set; }

    /// <summary>Returns the place of the letter under the pointer, or -1.</summary>
    public static int LetterAt(TextLayout layout, Point point)
    {
        var hit = layout.HitTestPoint(point);
        return hit.IsInside ? hit.CharacterHit.FirstCharacterIndex : -1;
    }

    /// <summary>Gets ready for a text, of which no word has been chosen yet.</summary>
    public async Task StartAsync(string text)
    {
        Stop();
        Show(Strings.ClickWord);
        await OfferSpeechAsync(text);
    }

    /// <summary>Shows what a part of a text means.</summary>
    /// <returns>Null when nothing was found, or when the user has already asked about something else.</returns>
    public async Task<WordMeaning?> ExplainAsync(string text, int start, int length)
    {
        if (Help is null) return null;
        _work.Cancel();
        _work = new CancellationTokenSource();
        var token = _work.Token;
        var word = text.Substring(start, length);
        Show(word + Arrow);
        await OfferSpeechAsync(word);
        try
        {
            var meaning = await Help.ExplainAsync(text, start, length, token);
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

    /// <summary>Stops reading aloud and looking for a meaning.</summary>
    public void Stop()
    {
        _work.Cancel();
        Help?.Stop();
    }

    // The button reads what the user has chosen last
    private async Task OfferSpeechAsync(string original)
    {
        _original = original;
        SpeakButton.IsVisible = Help is not null && await Help.CanSpeakAsync();
    }

    private void Show(string text, WordMeaning? meaning = null)
    {
        Line.Inlines!.Clear();
        Line.Inlines.Add(new Run(text));
        if (meaning is null) return;
        Line.Inlines.Add(new Run(meaning.InText ?? meaning.Alone) { Foreground = (IBrush?)this.FindResource("Text") });
        if (meaning is { InText: not null, Alone: not null }) Line.Inlines.Add(new Run("  ·  " + meaning.Alone));
    }

    private void OnSpeakClick(object? sender, RoutedEventArgs e) => Help?.Speak(_original);
}
