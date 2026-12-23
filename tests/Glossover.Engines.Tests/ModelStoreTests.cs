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
    public async Task Refuses_plain_http()
    {
        var file = new ModelFile("model.onnx", new Uri("http://example.com/model"), Content.Length, Hash);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Store.GetAsync(file, cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(0, _server.Requests);
    }

    private sealed class FakeServer : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Content) });
        }
    }
}
