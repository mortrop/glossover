using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
using Glossover.Core.Text;
using Glossover.Core.Translation;
using Glossover.Engines.Models;
using Glossover.Engines.Ocr;
using Glossover.Engines.Translation;

namespace Glossover.App.Services;

/// <summary>
/// Loads the engines for the chosen languages. Frees their memory when nobody uses them
/// for a while, because loading them again takes only a moment.
/// </summary>
public sealed class TranslationService : IDisposable
{
    private readonly TimeSpan _idleTime;
    private readonly Timer _idleTimer;
    private readonly ModelStore _store;
    private readonly SemaphoreSlim _loading = new(1);
    private PaddleTextReader? _reader;
    private readonly GlossaryStore _glossaries;
    private FirefoxTranslator? _engine;
    private ITranslator? _translator;
    private ModelFile? _recognizer;
    private (string From, string To) _loaded;
    private string _status = "";

    public TranslationService(string modelsFolder, TimeSpan idleTime, GlossaryStore glossaries)
    {
        _glossaries = glossaries;
        _store = new ModelStore(modelsFolder, new HttpClient());
        _idleTime = idleTime;
        _idleTimer = new Timer(_ => UnloadIfFree());
    }

    /// <summary>Whether to read with the larger model from now on, if the language has one.</summary>
    public bool IsAccurate { get; set; }

    /// <summary>The last text sent to <see cref="StatusChanged"/>.</summary>
    public string Status => _status;

    /// <summary>Raised on any thread with a short text for the user.</summary>
    public event Action<string>? StatusChanged;

    /// <summary>Downloads and loads whatever is missing for this pair.</summary>
    public async Task PrepareAsync(string from, string to)
    {
        await _loading.WaitAsync();
        try
        {
            var recognizer = PaddleModels.RecognizerFor(from, IsAccurate);
            if (_reader is not null && _recognizer == recognizer && _loaded == (from, to))
            {
                SetStatus(Strings.Ready);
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

            if (_loaded == (from, to))
            {
                SetStatus(Strings.Ready);
                return;
            }

            // Two sets of models would take twice the memory
            _translator?.Dispose();
            _translator = _engine = null;
            _loaded = default;

            var engine = await FirefoxTranslator.CreateAsync(from, to, _store, new DownloadStatus(this));
            await Task.Run(() => engine.Translate(["Hello"]));
            _engine = engine;
            _loaded = (from, to);
            _translator = AddTerms(engine);
            SetStatus(Strings.Ready);
        }
        catch (Exception e)
        {
            SetStatus(e switch
            {
                HttpRequestException => Strings.Offline,
                NotSupportedException => Strings.NotSupported,
                _ => Strings.Failed,
            });
            throw;
        }
        finally
        {
            _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
            _loading.Release();
        }
    }

    /// <summary>Uses a changed glossary from now on.</summary>
    public async Task ReloadGlossaryAsync()
    {
        await _loading.WaitAsync();
        try
        {
            // This also forgets the translations made with the old one
            if (_engine is not null) _translator = AddTerms(_engine);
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

    /// <summary>Runs work that needs the models on a background thread, one at a time.</summary>
    public async Task<T> RunAsync<T>(
        string from, string to, Func<ITextReader, ITranslator, T> work, CancellationToken cancellationToken)
    {
        await PrepareAsync(from, to);
        await _loading.WaitAsync(cancellationToken);
        _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
        try
        {
            return await Task.Run(() => work(_reader!, _translator!), cancellationToken);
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
        _translator?.Dispose();
        _translator = _engine = null;
        _loaded = default;
    }

    private CachedTranslator AddTerms(FirefoxTranslator engine)
    {
        var glossary = _glossaries.Load(_loaded.From, _loaded.To);
        return new(new TermTranslator(engine, glossary), PhraseBook.Load(_loaded.From, _loaded.To).With(glossary));
    }

    private async Task<PaddleTextReader> LoadReaderAsync(ModelFile recognizer)
    {
        var detector = PaddleModels.Detector;
        await _store.GetAllAsync([detector, recognizer], new DownloadStatus(this));
        return await Task.Run(() =>
        {
            var reader = new PaddleTextReader(_store.PathOf(detector), _store.PathOf(recognizer));
            // The first run is much slower, so do it before the user is waiting
            reader.Read(new ImageFrame(new byte[640 * 320 * 4], 640, 320, 640 * 4));
            return reader;
        });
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
