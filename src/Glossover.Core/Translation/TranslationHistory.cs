using System.Collections.ObjectModel;

namespace Glossover.Core.Translation;

/// <summary>A text that was translated on the screen.</summary>
public sealed record HistoryEntry(string Source, string Translation, DateTime Time);

/// <summary>
/// The last translations, from the newest. Kept in memory only, because the texts come
/// from the user's screen.
/// </summary>
public sealed class TranslationHistory(TimeProvider clock, int capacity = 500)
{
    private readonly ObservableCollection<HistoryEntry> _entries = [];

    /// <summary>Raises events, so a list on the screen follows the changes.</summary>
    public ReadOnlyObservableCollection<HistoryEntry> Entries => field ??= new(_entries);

    public void Add(string source, string translation)
    {
        // The same text again, or a dialogue that has grown since it was read
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var old = _entries[i].Source;
            if (old == source || (i == 0 && source.StartsWith(old, StringComparison.Ordinal))) _entries.RemoveAt(i);
        }

        _entries.Insert(0, new HistoryEntry(source, translation, clock.GetLocalNow().DateTime));
        if (_entries.Count > capacity) _entries.RemoveAt(capacity);
    }

    public void Clear() => _entries.Clear();
}
