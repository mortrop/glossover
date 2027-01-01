using System.Globalization;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Glossover.Core.Translation;
using Glossover.Linux.App.Controls;
using Glossover.Services;

namespace Glossover.Linux.App.Preferences;

/// <summary>The user's own translations for one pair of languages. Changes work at once.</summary>
public sealed partial class GlossaryWindow : GlassWindow
{
    private static readonly FilePickerFileType[] FileTypes = [new("CSV") { Patterns = ["*.csv", "*.txt", "*.tsv"] }];

    private readonly GlossaryStore _store;
    private Glossary _glossary;

    public GlossaryWindow(GlossaryStore store, string from, string to)
    {
        InitializeComponent();
        _store = store;
        (From, To) = (from, to);
        _glossary = store.Load(from, to);
        Heading.Details = $"{from} → {to}".ToUpperInvariant();
        SourceBox.TextChanged += (_, _) => CheckText();
        TargetBox.TextChanged += (_, _) => CheckText();
        TermList.SelectionChanged += (_, _) => Edit(TermList.SelectedItem as Term);
        ShowTerms();
        Opened += (_, _) => SourceBox.Focus();
    }

    public string From { get; }

    public string To { get; }

    private void ShowTerms()
    {
        TermList.ItemsSource = _glossary.Terms;
        EmptyText.IsVisible = _glossary.Terms.Count == 0;
        ExportButton.IsEnabled = _glossary.Terms.Count > 0;
        CheckText();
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

    private void CheckText() =>
        AddButton.IsEnabled = !string.IsNullOrWhiteSpace(SourceBox.Text) && !string.IsNullOrWhiteSpace(TargetBox.Text);

    private void OnAddClick(object? sender, RoutedEventArgs e)
    {
        Change(_glossary.With([new Term(SourceBox.Text!, TargetBox.Text!)]));
        SourceBox.Clear();
        TargetBox.Clear();
        SourceBox.Focus();
    }

    private void OnRemoveClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: Term term }) Change(_glossary.Without(term));
    }

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { FileTypeFilter = FileTypes });
        if (files.FirstOrDefault()?.TryGetLocalPath() is not { } path) return;
        TryWithFile(() =>
        {
            var imported = GlossaryStore.Read(path).Terms;
            if (imported.Count > 0) Change(_glossary.With(imported));
            Message.Text = Strings.Imported(imported.Count);
        });
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            FileTypeChoices = FileTypes,
            SuggestedFileName = $"glossover-{From}-{To}.csv",
        });
        if (file?.TryGetLocalPath() is not { } path) return;

        // Spreadsheets expect the separator of the system
        var separator = CultureInfo.CurrentCulture.TextInfo.ListSeparator is ";" ? ';' : ',';
        TryWithFile(() => GlossaryStore.Write(path, _glossary, separator));
    }
}
