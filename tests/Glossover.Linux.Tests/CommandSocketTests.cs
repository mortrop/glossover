namespace Glossover.Linux.Tests;

public sealed class CommandSocketTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("gl-").FullName;

    private string FilePath => Path.Combine(_folder, "s");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Passes_commands_to_the_running_copy()
    {
        Assert.False(CommandSocket.TrySend("area", FilePath));

        using (var socket = CommandSocket.Open(FilePath))
        {
            var received = new TaskCompletionSource<string>();
            socket.Received += received.SetResult;
            socket.Start();

            Assert.True(CommandSocket.TrySend("area", FilePath));
            Assert.Equal("area", await received.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        }

        Assert.False(CommandSocket.TrySend("area", FilePath));
    }

    [Fact]
    public void Starts_after_a_copy_that_was_killed()
    {
        File.WriteAllText(FilePath, "");

        using var socket = CommandSocket.Open(FilePath);

        Assert.True(CommandSocket.TrySend("area", FilePath));
    }
}
