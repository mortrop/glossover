using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using BergamotTranslatorSharp;
using Glossover.Core.Translation;
using Glossover.Engines.Models;

namespace Glossover.Engines.Translation;

/// <summary>Offline translation on the processor with the models made for Firefox.</summary>
public sealed partial class FirefoxTranslator : IPartTranslator
{
    private readonly Lock _lock = new();
    private readonly BlockingService _service;
    private readonly bool _usesSpaces;

    static FirefoxTranslator()
    {
        // The engine closes the whole app when a path has other letters than English ones
        // and the encoding of the process is not set. On Windows it does not need this.
        const int characters = 0;
        if (OperatingSystem.IsLinux()) SetLocale(characters, "C.UTF-8");
    }

    private FirefoxTranslator(string[] configs, bool usesSpaces)
    {
        _service = configs.Length == 1 ? new BlockingService(configs[0]) : new BlockingService(configs[0], configs[1]);
        _usesSpaces = usesSpaces;
    }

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
            () => new FirefoxTranslator([.. route.Select(model => WriteConfig(model, store))], to is not ("ja" or "zh" or "zh_hant")),
            cancellationToken);
    }

    public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0) return [];
        if (_usesSpaces) texts = [.. texts.Select(text => EndOfSentence.Replace(text, " "))];
        lock (_lock) return [.. _service.Translate(texts)];
    }

    public IReadOnlyList<(int Start, string Text)> TranslatePart(string text, int start, int length)
    {
        if (_usesSpaces)
        {
            var ends = EndOfSentence.Matches(text).Select(match => match.Index).ToList();
            length += ends.Count(end => end > start && end < start + length);
            start += ends.Count(end => end <= start);
            text = EndOfSentence.Replace(text, " ");
        }

        // The engine puts a tag around the same words in the translation
        var marked = $"{Encode(text[..start])}<b>{Encode(text.Substring(start, length))}</b>{Encode(text[(start + length)..])}";
        string translation;
        lock (_lock) translation = _service.Translate(marked, html: true);

        var parts = new List<(int, string)>();
        var plain = new StringBuilder();
        foreach (var piece in translation.Split("<b>"))
        {
            var end = piece.IndexOf("</b>", StringComparison.Ordinal);
            if (end >= 0)
            {
                var part = WebUtility.HtmlDecode(piece[..end]);
                parts.Add((plain.Length, part));
                plain.Append(part);
            }

            plain.Append(WebUtility.HtmlDecode(end < 0 ? piece : piece[(end + "</b>".Length)..]));
        }

        return parts;
    }

    public void Dispose() => _service.Dispose();

    // The engine reads only these. Others, such as &#243;, would be letters to translate.
    private static string Encode(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    // The engine copies what is between two sentences, and Japanese and Chinese have nothing there
    [GeneratedRegex("(?<=[。！？])(?=[^\\s。！？…」』）”’])")]
    private static partial Regex EndOfSentence { get; }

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

    [LibraryImport("libc", EntryPoint = "setlocale", StringMarshalling = StringMarshalling.Utf8)]
    private static partial nint SetLocale(int category, string locale);
}
