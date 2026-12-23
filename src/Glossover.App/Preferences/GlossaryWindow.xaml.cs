using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Glossover.App.Controls;
using Glossover.App.Services;
using Glossover.Core.Imaging;
using Glossover.Core.Translation;
using Glossover.Windows;
using Microsoft.Win32;

namespace Glossover.App.Preferences;

/// <summary>The user's own translations for one pair of languages. Changes work at once.</summary>
public partial class GlossaryWindow : Window
{
    private const double ShadowMargin = 24;
    private const int BlurFactor = 8;
    private const string FileFilter = "CSV|*.csv;*.txt;*.tsv";

    private readonly GlossaryStore _store;
    private Glossary _glossary;

    public GlossaryWindow(GlossaryStore store, string from, string to)
    {
        InitializeComponent();
        _store = store;
        (From, To) = (from, to);
        _glossary = store.Load(from, to);
        LanguagesText.Text = $"{from} → {to}".ToUpperInvariant();
        TermList.SelectionChanged += (_, _) => Edit(TermList.SelectedItem as Term);
        ShowTerms();
        SourceBox.Focus();
    }

    public string From { get; }

    public string To { get; }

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

    private void ShowTerms()
    {
        TermList.ItemsSource = _glossary.Terms;
        EmptyText.Visibility = _glossary.Terms.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ExportButton.IsEnabled = _glossary.Terms.Count > 0;
        OnTyped(this, null);
    }

    private void Change(Glossary glossary)
    {
        _glossary = glossary;
        Message.Text = "";
        ShowTerms();
        TryWithFile(() => _store.Save(From, To, glossary));
    }

    private void Edit(Term? term)
    {
        if (term is null) return;
        SourceBox.Text = term.Source;
        TargetBox.Text = term.Target;
        TargetBox.Focus();
        TargetBox.SelectAll();
    }

    private void TryWithFile(Action action)
    {
        try
        {
            action();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Message.Text = Strings.FileFailed;
        }
    }

    private void OnTyped(object sender, TextChangedEventArgs? e) =>
        AddButton.IsEnabled = !string.IsNullOrWhiteSpace(SourceBox.Text) && !string.IsNullOrWhiteSpace(TargetBox.Text);

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        Change(_glossary.With([new Term(SourceBox.Text, TargetBox.Text)]));
        SourceBox.Clear();
        TargetBox.Clear();
        SourceBox.Focus();
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e) =>
        Change(_glossary.Without((Term)((FrameworkElement)sender).DataContext));

    private void OnImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = FileFilter };
        if (dialog.ShowDialog(this) != true) return;
        TryWithFile(() =>
        {
            var imported = GlossaryStore.Read(dialog.FileName).Terms;
            if (imported.Count > 0) Change(_glossary.With(imported));
            Message.Text = Strings.Imported(imported.Count);
        });
    }

    private void OnExportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = FileFilter, FileName = $"glossover-{From}-{To}.csv" };
        if (dialog.ShowDialog(this) != true) return;

        // Spreadsheets expect the separator of the system
        var separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator is ";" ? ';' : ',';
        TryWithFile(() => GlossaryStore.Write(dialog.FileName, _glossary, separator));
    }

    private void OnDragStart(object sender, MouseButtonEventArgs e) => DragMove();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
