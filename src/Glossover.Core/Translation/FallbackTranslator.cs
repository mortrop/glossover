namespace Glossover.Core.Translation;

/// <summary>
/// Translates online, and on this computer when that fails. After a failure it leaves
/// the service alone for a moment, so that not every text has to wait for the same problem.
/// </summary>
public sealed class FallbackTranslator(ITranslator online, ITranslator offline, TimeProvider clock) : ITranslator
{
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(30);

    private long _failedAt;

    /// <summary>The reason why texts are translated offline now, or null.</summary>
    public OnlineProblem? Problem { get; private set; }

    public int BatchSize => Problem is null ? online.BatchSize : offline.BatchSize;

    public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (Problem is null || clock.GetElapsedTime(_failedAt) >= Pause)
        {
            try
            {
                var result = online.Translate(texts, cancellationToken);
                Problem = null;
                return result;
            }
            catch (TranslationUnavailableException e)
            {
                Problem = e.Problem;
                _failedAt = clock.GetTimestamp();
            }
        }

        return offline.Translate(texts, cancellationToken);
    }

    public void Dispose()
    {
        online.Dispose();
        offline.Dispose();
    }
}
