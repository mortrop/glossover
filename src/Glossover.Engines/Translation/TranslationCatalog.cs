using System.Reflection;
using System.Text.Json;
using Glossover.Engines.Models;

namespace Glossover.Engines.Translation;

/// <summary>Files of one model, which translates in one direction.</summary>
public sealed record TranslationModel(
    ModelFile Model, ModelFile Shortlist, ModelFile SourceVocabulary, ModelFile TargetVocabulary)
{
    public IReadOnlyCollection<ModelFile> Files =>
        [.. new[] { Model, Shortlist, SourceVocabulary, TargetVocabulary }.Distinct()];
}

/// <summary>Language pairs that the Firefox Translations models can handle.</summary>
public sealed class TranslationCatalog
{
    private const string Host =
        "https://storage.googleapis.com/moz-fx-translations-data--303e-prod-translations-data/";

    // Most models translate from or to English, so other pairs go through it
    private const string Pivot = "en";

    private readonly Dictionary<string, TranslationModel> _models = [];

    private TranslationCatalog(Dictionary<string, Entry> entries)
    {
        foreach (var (pair, entry) in entries)
        {
            var source = ToModelFile(pair, entry.SourceVocabulary);
            _models[pair] = new TranslationModel(
                ToModelFile(pair, entry.Model),
                ToModelFile(pair, entry.Shortlist),
                source,
                entry.TargetVocabulary is { } target ? ToModelFile(pair, target) : source);
        }

        SourceLanguages = [.. _models.Keys.Select(pair => pair.Split('-')[0]).Distinct().Order()];
        TargetLanguages = [.. _models.Keys.Select(pair => pair.Split('-')[1]).Distinct().Order()];
    }

    public static TranslationCatalog Default { get; } = Load();

    public IReadOnlyList<string> SourceLanguages { get; }

    public IReadOnlyList<string> TargetLanguages { get; }

    /// <summary>Models to run one after another. Empty when the pair is not supported.</summary>
    public IReadOnlyList<TranslationModel> FindRoute(string from, string to)
    {
        if (from == to) return [];
        if (_models.TryGetValue($"{from}-{to}", out var direct)) return [direct];
        return _models.TryGetValue($"{from}-{Pivot}", out var first)
            && _models.TryGetValue($"{Pivot}-{to}", out var second) ? [first, second] : [];
    }

    private static TranslationCatalog Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("models.json")!;
        return new(JsonSerializer.Deserialize<Dictionary<string, Entry>>(stream, JsonSerializerOptions.Web)!);
    }

    private static ModelFile ToModelFile(string pair, EntryFile file) => new(
        $"mt/{pair}/{Path.GetFileNameWithoutExtension(file.Path)}",
        new Uri(Host + file.Path), file.Size, file.Sha256);

    private sealed record Entry(
        EntryFile Model, EntryFile Shortlist, EntryFile SourceVocabulary, EntryFile? TargetVocabulary);

    private sealed record EntryFile(string Path, long Size, string Sha256);
}
