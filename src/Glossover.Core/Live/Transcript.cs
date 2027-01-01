using System.Collections.ObjectModel;
using System.ComponentModel;
using Glossover.Core.Overlay;

namespace Glossover.Core.Live;

/// <summary>One text in a <see cref="Transcript"/>. It can still change, for example when a dialogue grows.</summary>
public sealed class TranscriptLine : INotifyPropertyChanged
{
    internal TranscriptLine(string source, string translation) => (Source, Translation) = (source, translation);

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Source { get; private set; }

    public string Translation { get; private set; }

    /// <summary>Whether the original is on the screen now.</summary>
    public bool IsCurrent
    {
        get;
        internal set
        {
            if (field == value) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCurrent)));
        }
    } = true;

    internal long GoneAt { get; set; }

    internal void Change(string source, string translation)
    {
        if ((Source, Translation) == (source, translation)) return;
        (Source, Translation) = (source, translation);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
    }
}

/// <summary>
/// What the live translation has shown, from the oldest, to be read next to the game like a chat.
/// Kept in memory only, because the texts come from the user's screen.
/// </summary>
public sealed class Transcript(TimeProvider clock, int capacity = 300)
{
    // A text can be lost for a moment, when something moves over it
    private static readonly TimeSpan ShortBreak = TimeSpan.FromSeconds(2);

    private readonly ObservableCollection<TranscriptLine> _lines = [];
    private List<(string Source, string Translation)> _shown = [];

    /// <summary>Raises events, so a list on the screen follows the changes.</summary>
    public ReadOnlyObservableCollection<TranscriptLine> Lines => field ??= new(_lines);

    /// <summary>Adds what is new and marks what is gone.</summary>
    /// <param name="blocks">Everything that is translated on the screen now.</param>
    public void Update(IEnumerable<TranslatedBlock> blocks)
    {
        // Texts that only move are given many times a second
        var shown = blocks.Select(block => (Source: block.Source.Text, block.Translation)).ToList();
        if (shown.SequenceEqual(_shown)) return;
        _shown = shown;

        var known = _lines.Where(line => line.IsCurrent).ToList();
        var unknown = new List<(string Source, string Translation)>();
        foreach (var text in shown)
        {
            if (!TryChange(known, text, line => TextSimilarity.AreSame(line.Source, text.Source))) unknown.Add(text);
        }

        foreach (var text in unknown)
        {
            // Dialogues often appear letter by letter
            if (TryChange(known, text, line => text.Source.StartsWith(line.Source, StringComparison.Ordinal))) continue;
            if (!TryReturn(text)) Add(text);
        }

        foreach (var line in known)
        {
            line.IsCurrent = false;
            line.GoneAt = clock.GetTimestamp();
        }

        while (_lines.Count > capacity) _lines.RemoveAt(0);
    }

    private static bool TryChange(
        List<TranscriptLine> lines, (string Source, string Translation) text, Predicate<TranscriptLine> isIt)
    {
        if (lines.Find(isIt) is not { } line) return false;
        lines.Remove(line);
        line.Change(text.Source, text.Translation);
        return true;
    }

    private bool TryReturn((string Source, string Translation) text)
    {
        var line = _lines.LastOrDefault(line => !line.IsCurrent
            && clock.GetElapsedTime(line.GoneAt) < ShortBreak
            && TextSimilarity.AreSame(line.Source, text.Source));
        if (line is null) return false;
        line.Change(text.Source, text.Translation);
        line.IsCurrent = true;
        return true;
    }

    // The newest text is always at the end, also when it was there before
    private void Add((string Source, string Translation) text)
    {
        if (_lines.FirstOrDefault(line => !line.IsCurrent && line.Source == text.Source) is { } old) _lines.Remove(old);
        _lines.Add(new TranscriptLine(text.Source, text.Translation));
    }
}
