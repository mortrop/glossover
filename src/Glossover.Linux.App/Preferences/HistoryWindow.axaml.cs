using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>Translations made since the app was started. Follows new ones while it is open.</summary>
public sealed partial class HistoryWindow : GlassWindow
{
    private static readonly FilePickerFileType Csv = new("CSV") { Patterns = ["*.csv"] };
    private static readonly FilePickerFileType Anki = new("Anki") { Patterns = ["*" + HistoryFile.AnkiExtension] };

    private readonly TranslationHistory _history;
    private IReadOnlyList<HistoryEntry> _found = [];

    public HistoryWindow(TranslationHistory history)
    {
        InitializeComponent();
        _history = history;
        SearchBox.TextChanged += (_, _) => ShowEntries();
        NotifyCollectionChangedEventHandler follow = (_, _) => ShowEntries();
        ((INotifyCollectionChanged)history.Entries).CollectionChanged += follow;
        Closed += (_, _) => ((INotifyCollectionChanged)history.Entries).CollectionChanged -= follow;
        ShowEntries();
        Opened += (_, _) => SearchBox.Focus();
    }

    private void ShowEntries()
    {
        var text = SearchBox.Text?.Trim() ?? "";
        _found = [.. _history.Entries.Where(entry =>
            entry.Source.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || entry.Translation.Contains(text, StringComparison.CurrentCultureIgnoreCase))];
        EntryList.ItemsSource = _found;
        EmptyText.Text = _history.Entries.Count == 0 ? Strings.NoHistory : Strings.NotFound;
        EmptyText.IsVisible = _found.Count == 0;
        ExportButton.IsEnabled = _found.Count > 0;
        ClearButton.IsEnabled = _history.Entries.Count > 0;
    }

    private async void OnCopyClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: HistoryEntry entry } || Clipboard is null) return;
        try
        {
            await Clipboard.SetTextAsync(entry.Translation);
            Message.Text = Strings.Copied;
        }
        catch (Exception)
        {
            Message.Text = Strings.CopyFailed;
        }
    }

    // Only what the search has found
    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        var entries = _found;
        var result = await StorageProvider.SaveFilePickerWithResultAsync(new FilePickerSaveOptions
        {
            FileTypeChoices = [Csv, Anki],
            SuggestedFileName = "glossover.csv",
        });
        if (result.File?.TryGetLocalPath() is not { } path) return;
        try
        {
            var isForAnki = result.SelectedFileType == Anki
                || path.EndsWith(HistoryFile.AnkiExtension, StringComparison.OrdinalIgnoreCase);
            HistoryFile.Write(path, entries, isForAnki);
            Message.Text = Strings.Exported(Path.GetFileName(path));
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            Message.Text = Strings.FileFailed;
        }
    }

    private void OnClearClick(object? sender, RoutedEventArgs e) => _history.Clear();
}
