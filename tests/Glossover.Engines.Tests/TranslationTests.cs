using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class TranslationTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public void Pairs_without_a_direct_model_go_through_English()
    {
        var catalog = TranslationCatalog.Default;

        Assert.Single(catalog.FindRoute("en", "pl"));
        Assert.Equal(2, catalog.FindRoute("ja", "pl").Count);
        Assert.Empty(catalog.FindRoute("pl", "pl"));
        Assert.Empty(catalog.FindRoute("en", "xx"));
    }

    [Fact]
    public async Task Translates_several_texts_in_order()
    {
        using var translator = await FirefoxTranslator.CreateAsync(
            "en", "pl", TestModels.Store, cancellationToken: Token);

        var result = translator.Translate(["The door is locked.", "I need a doctor."], Token);

        Assert.Equal(2, result.Count);
        Assert.Contains("drzwi", result[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lekarz", result[1], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_text_does_not_depend_on_others_translated_with_it()
    {
        using var translator = await FirefoxTranslator.CreateAsync(
            "en", "pl", TestModels.Store, cancellationToken: Token);
        string[] texts = ["New game", "Dungeon", "Old Fisherman", "Health", "Burning Steppes"];

        Assert.Equal(translator.Translate(texts, Token), texts.Select(text => translator.Translate([text], Token)[0]));
    }

    [Fact]
    public async Task Puts_a_space_between_sentences_that_had_none()
    {
        using var translator = await FirefoxTranslator.CreateAsync(
            "ja", "en", TestModels.Store, cancellationToken: Token);

        var result = translator.Translate(["昨夜、塔の明かりが消えました。年老いた船乗りを探してください。"], Token);

        Assert.Matches(@"\w\. \w", result[0]);
        Assert.DoesNotMatch(@"\w\.\w", result[0]);
    }

    [Fact]
    public async Task Shows_what_a_word_has_become_in_the_translation()
    {
        const string text = "Rock & roll <loud>. The guard at the gate will not let you pass.";
        using var translator = await FirefoxTranslator.CreateAsync(
            "en", "pl", TestModels.Store, cancellationToken: Token);

        var part = Assert.Single(translator.TranslatePart(text, text.IndexOf("gate", StringComparison.Ordinal), 4));

        Assert.StartsWith("bram", part.Text);
        Assert.StartsWith(part.Text, translator.Translate([text], Token)[0][part.Start..]);
    }

    [Fact]
    public async Task Shows_it_also_through_English_and_without_spaces()
    {
        const string text = "昨夜、塔の明かりが消えました。年老いた船乗りを探してください。";
        using var translator = await FirefoxTranslator.CreateAsync(
            "ja", "pl", TestModels.Store, cancellationToken: Token);

        var parts = translator.TranslatePart(text, text.IndexOf("船乗り", StringComparison.Ordinal), 3);

        Assert.Contains(parts, part => part.Text.Contains("żegl") || part.Text.Contains("maryn"));
    }

    [Fact]
    public async Task Uses_own_terms_inside_sentences()
    {
        using var translator = new TermTranslator(
            await FirefoxTranslator.CreateAsync(
                "en", "pl", TestModels.Store, cancellationToken: Token),
            new Glossary([new("Shrine", "Kapliczka"), new("Hollow Knight", "Hollow Knight")]));

        var result = translator.Translate(["Go to the Shrine.", "The Hollow Knight is waiting in the old tower."], Token);

        Assert.Contains("Kapliczk", result[0]);
        Assert.Contains("Hollow Knight", result[1]);
    }

    [Fact]
    public async Task Loads_models_from_a_folder_with_Polish_letters()
    {
        var folder = Directory.CreateTempSubdirectory("zażółć gęślą ").FullName;
        try
        {
            foreach (var file in TranslationCatalog.Default.FindRoute("en", "pl")[0].Files)
            {
                var copy = Path.Combine(folder, file.Path);
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(
                    await TestModels.Store.GetAsync(
                        file, cancellationToken: Token),
                    copy);
            }

            using var translator = await FirefoxTranslator.CreateAsync(
                "en", "pl", new(folder, new HttpClient()),
                cancellationToken: Token);

            Assert.Contains(
                "drzwi", translator.Translate(["The door is locked."], Token)[0], StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
