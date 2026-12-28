using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>Translations made since the app was started. Follows new ones while it is open.</summary>
public sealed partial class HistoryWindow : GlassWindow
{
    private readonly TranslationHistory _history;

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
        var found = _history.Entries.Where(entry =>
            entry.Source.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || entry.Translation.Contains(text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        EntryList.ItemsSource = found;
        EmptyText.Text = _history.Entries.Count == 0 ? Strings.NoHistory : Strings.NotFound;
        EmptyText.IsVisible = found.Count == 0;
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

    private void OnClearClick(object? sender, RoutedEventArgs e) => _history.Clear();
}
