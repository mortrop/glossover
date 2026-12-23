using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Core.Translation;
using Glossover.Windows;

namespace Glossover.App.Preferences;

/// <summary>Translations made since the app was started. Follows new ones while it is open.</summary>
public partial class HistoryWindow : Window
{
    private const double ShadowMargin = 24;
    private const int BlurFactor = 8;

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

    /// <summary>Uses a blurred picture as the background of the window.</summary>
    /// <param name="behind">What is on the screen under the whole window.</param>
    public void SetBackdrop(ImageFrame behind)
    {
        Glass.BackdropArea = new Rect(-ShadowMargin, -ShadowMargin, ActualWidth, ActualHeight);
        Glass.Backdrop = Blur.Shrink(behind, BlurFactor, radius: 3).ToBitmap();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        UpdateLayout();
        var area = WindowPlacement.GetBounds(new WindowInteropHelper(this).Handle);
        if (!area.IsEmpty) SetBackdrop(ScreenCapture.Take(area));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) Close();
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

    private void OnDragStart(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
