using Glossover.Engines.Models;

namespace Glossover.Engines.Tests;

/// <summary>Real models, downloaded on the first run. GLOSSOVER_MODELS sets the folder.</summary>
internal static class TestModels
{
    public static ModelStore Store { get; } = new(
        Environment.GetEnvironmentVariable("GLOSSOVER_MODELS")
            ?? Path.Combine(Path.GetTempPath(), "glossover-models"),
        new HttpClient());
}
