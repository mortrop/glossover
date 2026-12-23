using Glossover.Core.Imaging;
using Glossover.Core.Overlay;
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
    private ITranslator? _translator;
    private (string From, string To) _loaded;

    public TranslationService(string modelsFolder, TimeSpan idleTime)
    {
        _store = new ModelStore(modelsFolder, new HttpClient());
        _idleTime = idleTime;
        _idleTimer = new Timer(_ => UnloadIfFree());
    }

    /// <summary>Raised on any thread with a short text for the user.</summary>
    public event Action<string>? StatusChanged;

    /// <summary>Downloads and loads whatever is missing for this pair.</summary>
    public async Task PrepareAsync(string from, string to)
    {
        await _loading.WaitAsync();
        try
        {
            if (_reader is not null && _loaded == (from, to))
            {
                StatusChanged?.Invoke(Strings.Ready);
                return;
            }

            StatusChanged?.Invoke(Strings.Loading);
            _reader ??= await LoadReaderAsync();

            // Two sets of models would take twice the memory
            _translator?.Dispose();
            _translator = null;
            _loaded = default;

            var engine = await FirefoxTranslator.CreateAsync(from, to, _store, new DownloadStatus(this));
            await Task.Run(() => engine.Translate(["Hello"]));
            _translator = new CachedTranslator(engine, PhraseBook.Load(from, to));
            _loaded = (from, to);
            StatusChanged?.Invoke(Strings.Ready);
        }
        catch (Exception e)
        {
            StatusChanged?.Invoke(e switch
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

    public async Task<IReadOnlyList<TranslatedBlock>> TranslateAsync(
        ImageFrame picture, string from, string to, CancellationToken cancellationToken)
    {
        await PrepareAsync(from, to);
        await _loading.WaitAsync(cancellationToken);
        _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
        try
        {
            var pipeline = new PictureTranslator(_reader!, _translator!);
            return await Task.Run(() => pipeline.Translate(picture, cancellationToken), cancellationToken);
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
        _translator = null;
        _loaded = default;
    }

    private async Task<PaddleTextReader> LoadReaderAsync()
    {
        var detector = await _store.GetAsync(PaddleModels.Detector);
        var recognizer = await _store.GetAsync(PaddleModels.FastRecognizer);
        return await Task.Run(() =>
        {
            var reader = new PaddleTextReader(detector, recognizer);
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
            service.StatusChanged?.Invoke($"{Strings.Downloading} {percent}%");
        }
    }
}
