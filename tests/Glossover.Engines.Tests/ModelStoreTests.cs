using System.Net;
using System.Security.Cryptography;
using Glossover.Engines.Models;

namespace Glossover.Engines.Tests;

public sealed class ModelStoreTests : IDisposable
{
    private static readonly byte[] Content = [1, 2, 3, 4];
    private static readonly string Hash = Convert.ToHexString(SHA256.HashData(Content));

    private readonly string _folder = Directory.CreateTempSubdirectory("glossover-").FullName;
    private readonly FakeServer _server = new();

    private ModelStore Store => new(_folder, new HttpClient(_server));

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task Downloads_a_file_only_once()
    {
        var file = new ModelFile("ocr/model.onnx", new Uri("https://example.com/model"), Content.Length, Hash);

        await Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken);
        var path = await Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(Content, File.ReadAllBytes(path));
        Assert.Equal(1, _server.Requests);
    }

    [Fact]
    public async Task Rejects_a_changed_file_and_leaves_nothing_behind()
    {
        var file = new ModelFile("model.onnx", new Uri("https://example.com/model"), Content.Length, new string('0', 64));

        await Assert.ThrowsAsync<InvalidDataException>(
            () => Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task Downloads_an_incomplete_file_again()
    {
        var file = new ModelFile("model.onnx", new Uri("https://example.com/model"), Content.Length, Hash);
        await File.WriteAllBytesAsync(Store.PathOf(file), [1, 2], TestContext.Current.CancellationToken);
        Assert.False(Store.Has(file));

        await Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(Store.Has(file));
        Assert.Equal(Content, await File.ReadAllBytesAsync(Store.PathOf(file), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_broken_download_is_a_problem_with_the_connection()
    {
        var file = new ModelFile("model.onnx", new Uri("https://example.com/model"), Content.Length, Hash);
        _server.IsBroken = true;

        await Assert.ThrowsAsync<HttpRequestException>(
            () => Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task Deletes_what_an_interrupted_download_has_left()
    {
        string old = Path.Combine(_folder, "model.onnx.1.part"), current = Path.Combine(_folder, "model.onnx.2.part");
        await File.WriteAllBytesAsync(old, Content, TestContext.Current.CancellationToken);
        await File.WriteAllBytesAsync(current, Content, TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-2));

        var file = new ModelFile("model.onnx", new Uri("https://example.com/model"), Content.Length, Hash);
        await Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken);

        Assert.False(File.Exists(old));
        Assert.True(File.Exists(current));
    }

    [Fact]
    public async Task Refuses_plain_http()
    {
        var file = new ModelFile("model.onnx", new Uri("http://example.com/model"), Content.Length, Hash);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(0, _server.Requests);
    }

    private sealed class BrokenStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            throw new IOException("The response ended too early.");
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public int Requests { get; private set; }

        public bool IsBroken { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            HttpContent content = IsBroken ? new StreamContent(new BrokenStream()) : new ByteArrayContent(Content);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
