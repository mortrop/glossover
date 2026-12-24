using Glossover.Core.Translation;
using Glossover.Engines.Models;
using Glossover.Engines.Translation;

namespace Glossover.App.Services;

/// <summary>
/// Translates what the user writes. It works in the opposite direction than the screen,
/// so it has its own model, which is freed when nobody uses it for a while.
/// </summary>
public sealed class ReplyTranslator : IDisposable
{
    private readonly ModelStore _store;
    private readonly GlossaryStore _glossaries;
    private readonly TimeSpan _idleTime;
    private readonly Timer _idleTimer;
    private readonly SemaphoreSlim _lock = new(1);
    private readonly OnlineEngine _online;
    private ITranslator? _engine;
    private (string From, string To) _loaded;

    public ReplyTranslator(string modelsFolder, TimeSpan idleTime, GlossaryStore glossaries, OnlineEngine online)
    {
        _online = online;
        _store = new ModelStore(modelsFolder, new HttpClient());
        _glossaries = glossaries;
        _idleTime = idleTime;
        _idleTimer = new Timer(_ => UnloadIfFree());
    }

    /// <summary>Translates a text. The first time it may have to download a model.</summary>
    /// <exception cref="NotSupportedException">There is no model for this pair.</exception>
    public async Task<string> TranslateAsync(
        string text, string from, string to, IProgress<double>? download, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_engine is null || _loaded != (from, to))
            {
                Unload();
                var offline = await FirefoxTranslator.CreateAsync(from, to, _store, download, cancellationToken);
                _engine = _online.Create(from, to) is { } online
                    ? new FallbackTranslator(online, offline, TimeProvider.System)
                    : offline;
                _loaded = (from, to);
            }

            if (string.IsNullOrWhiteSpace(text)) return "";
            var engine = _engine;
            return await Task.Run(() => Translate(engine, text, from, to, cancellationToken), cancellationToken);
        }
        finally
        {
            _idleTimer.Change(_idleTime, Timeout.InfiniteTimeSpan);
            _lock.Release();
        }
    }

    /// <summary>Uses the changed online service from now on.</summary>
    public async Task RefreshAsync()
    {
        await _lock.WaitAsync();
        try
        {
            Unload();
        }
        finally
        {
            _lock.Release();
        }
    }

    public void Dispose()
    {
        _idleTimer.Dispose();
        Unload();
    }

    private string Translate(
        ITranslator engine, string text, string from, string to, CancellationToken cancellationToken)
    {
        // Names should come back the way they are on the screen
        var terms = _glossaries.Load(to, from).Terms.Select(term => new Term(term.Target, term.Source));
        var glossary = new Glossary(terms).With(_glossaries.Load(from, to).Terms);
        var phrase = PhraseBook.Load(from, to).With(glossary).Find(text);
        return phrase ?? new TermTranslator(engine, glossary).Translate([text], cancellationToken)[0].Trim();
    }

    private void UnloadIfFree()
    {
        // When busy, the running work starts the timer again
        if (!_lock.Wait(0)) return;
        try
        {
            Unload();
        }
        finally
        {
            _lock.Release();
        }
    }

    private void Unload()
    {
        _engine?.Dispose();
        _engine = null;
        _loaded = default;
    }
}
