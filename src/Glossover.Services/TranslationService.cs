using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;
using Glossover.Engines.Models;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;

namespace Glossover.Services;

/// <summary>
/// Loads the engines for the chosen languages. Frees their memory when nobody uses them
/// for a while, because loading them again takes only a moment.
/// </summary>
public sealed class TranslationService : IDisposable
{
    /// <summary>Used instead of a source language to recognise it from the text.</summary>
    public const string Detect = "auto";

    private const string FirstGuess = "en";

    // The error codes of Windows and Linux
    private const int WindowsDiskFull = unchecked((int)0x80070070);
    private const int LinuxDiskFull = 28;

    private readonly TimeSpan _idleTime;
    private readonly Timer _idleTimer;
    private readonly ModelStore _store;
    private readonly SemaphoreSlim _loading = new(1);
    private PaddleTextReader? _reader;
    private readonly GlossaryStore _glossaries;
    private FirefoxTranslator? _engine;
    private PhraseBook _phrases = new([]);
    private readonly OnlineEngine _online;
    private ITranslator? _translator;
    private FallbackTranslator? _fallback;
    private readonly LanguageFollower _follower;
    private ModelFile? _recognizer;
    private (string From, string To) _loaded;
    private string _status = "";

    public TranslationService(
        string modelsFolder,
        TimeSpan idleTime,
        GlossaryStore glossaries,
        OnlineEngine online,
        Func<string, IReadOnlyList<string>> detectLanguage)
    {
        _glossaries = glossaries;
        _online = online;
        _follower = new LanguageFollower(detectLanguage, CanTranslate, FirstGuess);
        _store = new ModelStore(modelsFolder, new HttpClient());
        _idleTime = idleTime;
        _idleTimer = new Timer(_ => UnloadIfFree());
    }

    /// <summary>Whether to read with the larger model from now on, if the language has one.</summary>
    public bool IsAccurate { get; set; }

    /// <summary>Replaces <see cref="Detect"/> with the language that was found last.</summary>
    public string Resolve(string from) => from == Detect ? _follower.Language : from;

    /// <summary>The last text sent to <see cref="StatusChanged"/>.</summary>
    public string Status => _status;

    private string ReadyStatus => _fallback?.Problem is { } problem ? Strings.WorksOffline(problem) : Strings.Ready;

    /// <summary>Raised on any thread with a short text for the user.</summary>
    public event Action<string>? StatusChanged;

    /// <summary>Downloads and loads whatever is missing for this pair.</summary>
    public async Task PrepareAsync(string from, string to)
    {
        await _loading.WaitAsync();
        try
        {
            var recognizer = PaddleModels.RecognizerFor(from, IsAccurate);
            var pair = (From: Resolve(from), To: to);

            // The detected language can be the one of the user. Then there is nothing to load yet.
            var isPairReady = _loaded == pair || (from == Detect && pair.From == to);
            if (_reader is not null && _recognizer == recognizer && isPairReady)
            {
                SetStatus(ReadyStatus);
                return;
            }

            SetStatus(Strings.Loading);
            if (_reader is null || _recognizer != recognizer)
            {
                var reader = await LoadReaderAsync(recognizer);
                _reader?.Dispose();
                _reader = reader;
                _recognizer = recognizer;
            }

            _reader.UsesPersianLetters = from == "fa";
            _reader.ReadsColumns = from == Detect || PaddleModels.HasColumns(from);

            if (!isPairReady) await LoadTranslatorAsync(pair.From, pair.To);
            SetStatus(ReadyStatus);
        }
        catch (Exception e)
        {
            ShowProblem(e);
            throw;
        }
        finally
        {
            _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
            _loading.Release();
        }
    }

    /// <summary>Uses the changed glossary and online service from now on.</summary>
    public async Task RefreshAsync()
    {
        await _loading.WaitAsync();
        try
        {
            // This also forgets the translations made before
            if (_engine is null) return;
            Connect(_engine);
            SetStatus(ReadyStatus);
        }
        finally
        {
            _loading.Release();
        }
    }

    public async Task<IReadOnlyList<TranslatedBlock>> TranslateAsync(
        ImageFrame picture, string from, string to, CancellationToken cancellationToken) =>
        await RunAsync(
            from, to,
            (reader, translator) => new PictureTranslator(reader, translator).Translate(picture, cancellationToken),
            cancellationToken);

    /// <summary>
    /// Explains a part of a translated text. This is always done on this computer, also when texts are
    /// translated online, because only the models here can show which words belong together.
    /// </summary>
    public async Task<WordMeaning?> ExplainAsync(
        string text, int start, int length, string from, string to, CancellationToken cancellationToken) =>
        await RunAsync(
            from, to,
            (_, _) => _engine is null ? null : WordMeaning.Find(_engine, _phrases, text, start, length),
            cancellationToken);

    /// <summary>Runs work that needs the models on a background thread, one at a time.</summary>
    public async Task<T> RunAsync<T>(
        string from, string to, Func<ITextReader, ITranslator, T> work, CancellationToken cancellationToken)
    {
        await PrepareAsync(from, to);
        await _loading.WaitAsync(cancellationToken);
        _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
        try
        {
            var result = await Task.Run(
                () => work(_reader!, from == Detect ? new DetectingTranslator(this, to) : _translator!), cancellationToken);
            SetStatus(ReadyStatus);
            return result;
        }
        finally
        {
            _loading.Release();
        }
    }

    public void Dispose()
    {
        _idleTimer.Dispose();
        Unload();
    }

    private void SetStatus(string status)
    {
        if (status == _status) return;
        _status = status;
        StatusChanged?.Invoke(status);
    }

    private void UnloadIfFree()
    {
        // When busy, the running work starts the timer again
        if (!_loading.Wait(0)) return;
        try
        {
            Unload();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive);
        }
        finally
        {
            _loading.Release();
        }
    }

    private void Unload()
    {
        _reader?.Dispose();
        _reader = null;
        UnloadTranslator();
    }

    private bool CanTranslate(string language) =>
        PaddleModels.CanDetect(language, IsAccurate) && TranslationCatalog.Default.SourceLanguages.Contains(language);

    private void ShowProblem(Exception exception) => SetStatus(exception switch
    {
        HttpRequestException => Strings.Offline,
        NotSupportedException => Strings.NotSupported,
        IOException { HResult: WindowsDiskFull or LinuxDiskFull } => Strings.DiskFull,
        _ => Strings.Failed,
    });

    private async Task LoadTranslatorAsync(string from, string to)
    {
        // Two sets of models would take twice the memory
        UnloadTranslator();
        var engine = await FirefoxTranslator.CreateAsync(from, to, _store, new DownloadStatus(this));
        await Task.Run(() => engine.Translate(["Hello"]));
        _engine = engine;
        _loaded = (from, to);
        Connect(engine);
    }

    private void UnloadTranslator()
    {
        _translator?.Dispose();
        _translator = _fallback = null;
        _engine = null;
        _loaded = default;
    }

    // Both engines have their own memory, so an offline translation is replaced when the service works again
    private void Connect(FirefoxTranslator engine)
    {
        var glossary = _glossaries.Load(_loaded.From, _loaded.To);
        var phrases = _phrases = PhraseBook.Load(_loaded.From, _loaded.To).With(glossary);
        CachedTranslator Complete(ITranslator translator) => new(new TermTranslator(translator, glossary), phrases);

        var offline = Complete(engine);
        _fallback = _online.Create(_loaded.From, _loaded.To, isDialogue: true) is { } online
            ? new FallbackTranslator(Complete(online), offline, TimeProvider.System)
            : null;
        _translator = _fallback is null ? offline : _fallback;
    }

    private async Task<PaddleTextReader> LoadReaderAsync(ModelFile recognizer)
    {
        var detector = PaddleModels.Detector;
        var alphabet = PaddleModels.AlphabetOf(recognizer);
        await _store.GetAllAsync(
            alphabet is null ? [detector, recognizer] : [detector, recognizer, alphabet], new DownloadStatus(this));
        return await Task.Run(() =>
        {
            var reader = new PaddleTextReader(
                _store.PathOf(detector), _store.PathOf(recognizer), alphabet is null ? null : _store.PathOf(alphabet));
            // The first run is much slower, so do it before the user is waiting
            reader.Read(new ImageFrame(new byte[640 * 320 * 4], 640, 320, 640 * 4));
            return reader;
        });
    }

    // Runs in the background while the service is locked, so it may change the models
    private sealed class DetectingTranslator(TranslationService service, string to) : ITranslator
    {
        public int BatchSize => service._translator?.BatchSize ?? int.MaxValue;

        public IReadOnlyList<string> Translate(
            IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            var isForeign = service._follower.Follow(texts, to);
            var foreign = texts.Where((_, index) => isForeign[index]).ToList();
            var from = service._follower.Language;
            if (foreign.Count == 0 || from == to) return texts;

            if (service._loaded != (from, to))
            {
                try
                {
                    service.LoadTranslatorAsync(from, to).GetAwaiter().GetResult();
                }
                catch (Exception e)
                {
                    service.ShowProblem(e);
                    throw;
                }
            }

            var translations = new Queue<string>(service._translator!.Translate(foreign, cancellationToken));
            return [.. texts.Select((text, index) => isForeign[index] ? translations.Dequeue() : text)];
        }

        public void Dispose()
        {
        }
    }

    private sealed class DownloadStatus(TranslationService service) : IProgress<double>
    {
        private int _last = -1;

        public void Report(double value)
        {
            var percent = (int)(value * 100);
            if (percent == _last) return;
            _last = percent;
            service.SetStatus($"{Strings.Downloading} {percent}%");
        }
    }
}
