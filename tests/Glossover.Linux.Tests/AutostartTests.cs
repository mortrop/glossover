namespace Glossover.Linux.Tests;

public sealed class AutostartTests : IDisposable
{
    private const string Variable = "XDG_CONFIG_HOME";

    private readonly string? _before = Environment.GetEnvironmentVariable(Variable);
    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;

    public AutostartTests() => Environment.SetEnvironmentVariable(Variable, _folder);

    private string FilePath => Path.Combine(_folder, "autostart", "glossover.desktop");

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(Variable, _before);
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Can_be_turned_on_and_off()
    {
        Assert.False(Autostart.IsEnabled);
        Autostart.IsEnabled = true;
        Assert.True(Autostart.IsEnabled);
        Assert.Contains(Autostart.QuietArgument, File.ReadAllText(FilePath));
        Autostart.IsEnabled = false;
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Is_off_when_another_copy_of_the_app_is_started()
    {
        Autostart.IsEnabled = true;
        File.WriteAllText(FilePath, File.ReadAllText(FilePath).Replace("Exec=", "Exec=/old", StringComparison.Ordinal));
        Assert.False(Autostart.IsEnabled);
    }
}
