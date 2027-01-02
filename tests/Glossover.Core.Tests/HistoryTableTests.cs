using Glossover.Core.Translation;

namespace Glossover.Core.Tests;

public class HistoryTableTests
{
    private static readonly HistoryEntry[] Entries =
    [
        new("#1: \"Run\"; now", "#1: „Biegnij”; teraz", new DateTime(2027, 1, 2, 18, 5, 30)),
        new("Hello, you", "Cześć, ty", new DateTime(2027, 1, 2, 9, 30, 0)),
    ];

    [Fact]
    public void A_table_starts_with_the_oldest() => Assert.Equal(
        "source,target,time\r\n"
        + "\"Hello, you\",\"Cześć, ty\",2027-01-02 09:30\r\n"
        + "\"#1: \"\"Run\"\"; now\",\"#1: „Biegnij”; teraz\",2027-01-02 18:05\r\n",
        HistoryTable.ToCsv(Entries));

    [Fact]
    public void A_table_can_be_imported_as_a_glossary() => Assert.Equal(
        Entries.Select(entry => new Term(entry.Source, entry.Translation)).ToHashSet(),
        Glossary.Parse(HistoryTable.ToCsv(Entries, ';')).Terms.ToHashSet());

    [Fact]
    public void Cards_for_anki_do_not_depend_on_what_is_in_the_texts() => Assert.Equal(
        "#separator:tab\r\n#html:false\r\n"
        + "Hello, you\tCześć, ty\r\n"
        + "\"#1: \"\"Run\"\"; now\"\t\"#1: „Biegnij”; teraz\"\r\n",
        HistoryTable.ToAnki(Entries));
}
