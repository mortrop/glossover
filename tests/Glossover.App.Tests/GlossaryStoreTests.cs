using System.Text;
using Glossover.App.Services;
using Glossover.Core.Translation;

namespace Glossover.App.Tests;

public sealed class GlossaryStoreTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void Keeps_each_pair_of_languages_separately()
    {
        var store = new GlossaryStore(_folder);
        store.Save("en", "pl", new Glossary([new("Shrine", "Kapliczka")]));

        Assert.Equal([new("Shrine", "Kapliczka")], new GlossaryStore(_folder).Load("en", "pl").Terms);
        Assert.Empty(store.Load("en", "de").Terms);
    }

    [Fact]
    public void Reads_files_with_different_encodings()
    {
        var path = Path.Combine(_folder, "terms.csv");
        foreach (var encoding in new[] { new UTF8Encoding(false), new UTF8Encoding(true), Encoding.Unicode })
        {
            File.WriteAllText(path, "Hunter;Łowca", encoding);
            Assert.Equal([new("Hunter", "Łowca")], GlossaryStore.Read(path).Terms);
        }
    }
}
