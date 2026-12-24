using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class TermTranslatorTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Go to the Shrine now.", "Go to the Kapliczka now.")]
    [InlineData("shrine", "Kapliczka")]
    [InlineData("Shrines are old.", "Shrines are old.")]
    [InlineData("I drink a stamina potion or a potion.", "I drink a Mikstura Kondycji or a mikstura.")]
    [InlineData("Potion restored.", "Mikstura restored.")]
    [InlineData("Come with us to the US.", "Come with us to the Stany.")]
    [InlineData("古い塔で騎士が待つ", "古い塔でRycerzが待つ")]
    public void Puts_own_terms_into_the_text(string text, string expected)
    {
        var engine = new Engine(sent => sent);

        Assert.Equal([expected], Create(engine).Translate([text], Token));
    }

    [Fact]
    public void Accepts_other_endings()
    {
        var engine = new Engine(sent => sent.Replace("Kapliczka", "Kapliczki"));

        Assert.Equal(["Go to Kapliczki"], Create(engine).Translate(["Go to Shrine"], Token));
        Assert.Equal(1, engine.Calls);
    }

    [Fact]
    public void Uses_a_code_when_the_term_gets_lost()
    {
        var engine = new Engine(sent => sent.Replace("Kapliczka", "Kaplaka"));

        Assert.Equal(
            ["Go to Kapliczka", "Nothing here", "X7 and Kapliczka"],
            Create(engine).Translate(["Go to Shrine", "Nothing here", "X7 and Shrine"], Token));
        Assert.Equal(2, engine.Calls);
    }

    [Fact]
    public void Keeps_the_first_result_when_the_code_gets_lost_too()
    {
        var engine = new Engine(_ => "nothing useful");

        Assert.Equal(["nothing useful"], Create(engine).Translate(["Go to Shrine"], Token));
    }

    private static TermTranslator Create(ITranslator engine) => new(engine, new Glossary(
    [
        new("Shrine", "Kapliczka"), new("potion", "mikstura"), new("Stamina Potion", "Mikstura Kondycji"),
        new("US", "Stany"), new("騎士", "Rycerz"),
    ]));

    private sealed class Engine(Func<string, string> translate) : ITranslator
    {
        public int Calls { get; private set; }

        public IReadOnlyList<string> Translate(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
        {
            Calls++;
            return [.. texts.Select(translate)];
        }

        public void Dispose()
        {
        }
    }
}
