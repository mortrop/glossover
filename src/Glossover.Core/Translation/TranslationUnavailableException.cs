namespace Glossover.Core.Translation;

/// <summary>Why an online service did not translate.</summary>
public enum OnlineProblem
{
    /// <summary>There is no connection or no answer in time.</summary>
    Unreachable,

    /// <summary>The key is wrong or has no access.</summary>
    KeyRejected,

    /// <summary>The account has no money left or sends too much.</summary>
    LimitReached,

    /// <summary>The user's own monthly limit was reached.</summary>
    OwnLimitReached,

    /// <summary>The service does not know the model or the address is wrong.</summary>
    WrongModel,

    /// <summary>The service answered with something else than a translation.</summary>
    BadAnswer,
}

/// <summary>An online service could not translate, so another engine has to do it.</summary>
public sealed class TranslationUnavailableException(OnlineProblem problem, Exception? cause = null)
    : Exception($"The online translation failed: {problem}.", cause)
{
    public OnlineProblem Problem { get; } = problem;
}
