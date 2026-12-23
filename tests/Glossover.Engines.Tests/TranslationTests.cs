using Glossover.Core.Translation;
using Glossover.Engines.Translation;

namespace Glossover.Engines.Tests;

public class TranslationTests
{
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
            "en", "pl", TestModels.Store, cancellationToken: TestContext.Current.CancellationToken);

        var result = translator.Translate(["The door is locked.", "I need a doctor."]);

        Assert.Equal(2, result.Count);
        Assert.Contains("drzwi", result[0], StringComparison.OrdinalIgnoreCase);
        Assert.Contains("lekarz", result[1], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Uses_own_terms_inside_sentences()
    {
        using var translator = new TermTranslator(
            await FirefoxTranslator.CreateAsync(
                "en", "pl", TestModels.Store, cancellationToken: TestContext.Current.CancellationToken),
            new Glossary([new("Shrine", "Kapliczka"), new("Hollow Knight", "Hollow Knight")]));

        var result = translator.Translate(["Go to the Shrine.", "The Hollow Knight is waiting in the old tower."]);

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
                        file, cancellationToken: TestContext.Current.CancellationToken),
                    copy);
            }

            using var translator = await FirefoxTranslator.CreateAsync(
                "en", "pl", new(folder, new HttpClient()),
                cancellationToken: TestContext.Current.CancellationToken);

            Assert.Contains(
                "drzwi", translator.Translate(["The door is locked."])[0], StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
