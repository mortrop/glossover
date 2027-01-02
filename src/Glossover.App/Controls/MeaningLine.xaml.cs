using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Glossover.Core.Translation;
using Glossover.Services;

namespace Glossover.App.Controls;

/// <summary>A line with a word, its meanings and a button that reads it aloud.</summary>
public sealed partial class MeaningLine : UserControl
{
    private const string Arrow = "  →  ";

    private CancellationTokenSource _work = new();
    private string _original = "";

    public MeaningLine() => InitializeComponent();

    public IWordHelp? Help { get; set; }

    /// <summary>Returns the place of the letter at a point of a text, or -1.</summary>
    public static int LetterAt(TextBlock text, Point point)
    {
        if (text.GetPositionFromPoint(point, snapToText: false) is not { } position) return -1;
        var index = position.GetTextRunLength(LogicalDirection.Backward);

        // On the second half of a letter this is already the place after it
        var end = position.GetCharacterRect(LogicalDirection.Backward);
        var isBefore = end.Top <= point.Y && point.Y < end.Bottom && point.X < end.X;
        return isBefore ? index - 1 : index;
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
        SpeakButton.Visibility =
            Help is not null && await Help.CanSpeakAsync() ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Show(string text, WordMeaning? meaning = null)
    {
        Line.Inlines.Clear();
        Line.Inlines.Add(new Run(text));
        if (meaning is null) return;
        Line.Inlines.Add(new Run(meaning.InText ?? meaning.Alone) { Foreground = (Brush)FindResource("Text") });
        if (meaning is { InText: not null, Alone: not null }) Line.Inlines.Add(new Run("  ·  " + meaning.Alone));
    }

    private void OnSpeakClick(object sender, RoutedEventArgs e) => Help?.Speak(_original);
}
