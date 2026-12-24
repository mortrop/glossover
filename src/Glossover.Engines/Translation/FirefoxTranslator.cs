using BergamotTranslatorSharp;
using Glossover.Core.Translation;
using Glossover.Engines.Models;

namespace Glossover.Engines.Translation;

/// <summary>Offline translation on the processor with the models made for Firefox.</summary>
public sealed class FirefoxTranslator : ITranslator
{
    private readonly Lock _lock = new();
    private readonly BlockingService _service;

    private FirefoxTranslator(string[] configs) => _service = configs.Length == 1
        ? new BlockingService(configs[0])
        : new BlockingService(configs[0], configs[1]);

    public int BatchSize => 12;

    /// <summary>Downloads the models if needed and loads them.</summary>
    /// <exception cref="NotSupportedException">There is no model for this pair.</exception>
    public static async Task<FirefoxTranslator> CreateAsync(
        string from,
        string to,
        ModelStore store,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var route = TranslationCatalog.Default.FindRoute(from, to);
        if (route.Count == 0) throw new NotSupportedException($"Cannot translate from {from} to {to}.");

        await store.GetAllAsync([.. route.SelectMany(model => model.Files)], progress, cancellationToken);
        return await Task.Run(
            () => new FirefoxTranslator([.. route.Select(model => WriteConfig(model, store))]),
            cancellationToken);
    }

    public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0) return [];
        lock (_lock) return [.. _service.Translate(texts)];
    }

    public void Dispose() => _service.Dispose();

    // The engine takes its settings from a file next to the model. The models also have a list
    // of likely words that makes them faster, but it is built from all texts translated at once,
    // so a button translated alone would get worse words than the same button among others.
    private static string WriteConfig(TranslationModel model, ModelStore store)
    {
        static string Name(ModelFile file) => Path.GetFileName(file.Path);
        var precision = Name(model.Model).Contains("alphas") ? "int8shiftAlphaAll" : "int8shiftAll";

        var path = Path.Combine(Path.GetDirectoryName(store.PathOf(model.Model))!, "config.yml");
        File.WriteAllText(path, $"""
            relative-paths: true
            models:
            - {Name(model.Model)}
            vocabs:
            - {Name(model.SourceVocabulary)}
            - {Name(model.TargetVocabulary)}
            beam-size: 1
            normalize: 1.0
            word-penalty: 0
            max-length-break: 128
            mini-batch-words: 1024
            workspace: 128
            max-length-factor: 2.0
            skip-cost: true
            cpu-threads: 0
            quiet: true
            quiet-translation: true
            gemm-precision: {precision}
            """);
        return path;
    }
}
