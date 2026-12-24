using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Translation;

namespace Glossover.App.Preferences;

/// <summary>Translations made since the app was started. Follows new ones while it is open.</summary>
public partial class HistoryWindow : GlassWindow
{
    private readonly TranslationHistory _history;
    private readonly ListCollectionView _view;

    public HistoryWindow(TranslationHistory history)
    {
        InitializeComponent();
        _history = history;
        _view = new ListCollectionView(history.Entries) { Filter = IsFound };
        EntryList.ItemsSource = _view;
        ((INotifyCollectionChanged)_view).CollectionChanged += OnEntriesChanged;
        Closed += (_, _) => _view.DetachFromSourceCollection();
        ShowState();
        SearchBox.Focus();
    }

    private bool IsFound(object item)
    {
        var (source, translation, _) = (HistoryEntry)item;
        var text = SearchBox.Text.Trim();
        return source.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            || translation.Contains(text, StringComparison.CurrentCultureIgnoreCase);
    }

    private void ShowState()
    {
        EmptyText.Text = _history.Entries.Count == 0 ? Strings.NoHistory : Strings.NotFound;
        EmptyText.Visibility = _view.IsEmpty ? Visibility.Visible : Visibility.Collapsed;
        ClearButton.IsEnabled = _history.Entries.Count > 0;
    }

    private void OnEntriesChanged(object? sender, NotifyCollectionChangedEventArgs e) => ShowState();

    private void OnSearch(object sender, TextChangedEventArgs e) => _view?.Refresh();

    private void OnCopyClick(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(((HistoryEntry)((FrameworkElement)sender).DataContext).Translation);
            Message.Text = Strings.Copied;
        }
        catch (ExternalException)
        {
            // Another program is holding the clipboard
            Message.Text = Strings.CopyFailed;
        }
    }

    private void OnClearClick(object sender, RoutedEventArgs e) => _history.Clear();
}
