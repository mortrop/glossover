using System.Text.RegularExpressions;
using Glossover.App.Services;

namespace Glossover.App.Tests;

public sealed partial class ProblemReportTests
{
    [Fact]
    public void Describes_the_computer()
    {
        Assert.Equal(
            "Windows 11 (26100), 2560×1440 + 1920×1080, 125%",
            ProblemReport.Describe(26100, [(2560, 1440), (1920, 1080)], 1.25));
        Assert.StartsWith("Windows 10 (19045)", ProblemReport.Describe(19045, [(1920, 1080)], 1), StringComparison.Ordinal);
    }

    [Fact]
    public void Fills_in_the_answers_of_the_form()
    {
        var form = File.ReadAllText(FindForm());
        var address = ProblemReport.Address("1.2.0", "ja", "en", "Windows 11 & more");

        Assert.Contains("version=1.2.0", address, StringComparison.Ordinal);
        Assert.Contains("languages=ja%20%E2%86%92%20en", address, StringComparison.Ordinal);
        Assert.Contains("system=Windows%2011%20%26%20more", address, StringComparison.Ordinal);
        Assert.All(
            Answer().Matches(address).Select(match => match.Groups[1].Value),
            name => Assert.Matches($@"(?m)^\s+id: {name}\r?$", form));
    }

    private static string FindForm()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!Directory.Exists(Path.Combine(folder.FullName, ".github"))) folder = folder.Parent!;
        return Path.Combine(folder.FullName, ".github", "ISSUE_TEMPLATE", "bug_report.yml");
    }

    [GeneratedRegex("&([a-z]+)=")]
    private static partial Regex Answer();
}
