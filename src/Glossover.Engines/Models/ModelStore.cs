using System.IO.Compression;
using System.Security.Cryptography;

namespace Glossover.Engines.Models;

/// <summary>Keeps model files on disk and downloads the missing ones.</summary>
public sealed class ModelStore(string folder, HttpClient http)
{
    public string PathOf(ModelFile file) => Path.Combine(folder, file.Path);

    public bool Has(ModelFile file) => File.Exists(PathOf(file));

    /// <summary>Downloads a file unless it is already there, and returns its path.</summary>
    /// <param name="progress">Receives the number of bytes downloaded so far.</param>
    /// <exception cref="InvalidDataException">The downloaded file has a different hash.</exception>
    public async Task<string> GetAsync(
        ModelFile file, IProgress<long>? progress = null, CancellationToken cancellationToken = default)
    {
        var path = PathOf(file);
        if (File.Exists(path)) return path;
        if (file.Url.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Models can only be downloaded over HTTPS.", nameof(file));

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var partial = $"{path}.{Guid.NewGuid():N}.part";
        try
        {
            await DownloadAsync(file, partial, progress, cancellationToken);
            File.Move(partial, path, overwrite: true);
            return path;
        }
        finally
        {
            File.Delete(partial);
        }
    }

    /// <summary>Downloads several files, one after another.</summary>
    /// <param name="progress">Receives values from 0 to 1.</param>
    public async Task GetAllAsync(
        IReadOnlyCollection<ModelFile> files,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var missing = files.Where(file => !Has(file)).ToList();
        double total = missing.Sum(file => file.Size);
        long done = 0;

        foreach (var file in missing)
        {
            var before = done;
            var fileProgress = progress is null
                ? null
                : new Relay(bytes => progress.Report((before + bytes) / total));
            await GetAsync(file, fileProgress, cancellationToken);
            done += file.Size;
        }
    }

    private async Task DownloadAsync(
        ModelFile file, string target, IProgress<long>? progress, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, file.Url);
        // Some hosts refuse requests that do not name a client
        request.Headers.UserAgent.ParseAdd("model-downloader/1.0");
        using var response = await http.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var source = file.Url.AbsolutePath.EndsWith(".gz", StringComparison.Ordinal)
            ? new GZipStream(body, CompressionMode.Decompress)
            : body;
        await using var output = File.Create(target);

        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            hash.AppendData(buffer, 0, read);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            total += read;
            // Protects the disk from a file that never ends
            if (total > file.Size) break;
            progress?.Report(total);
        }

        if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(file.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The downloaded file {file.Path} is damaged.");
    }

    // Unlike Progress<T>, calls the handler at once and in order
    private sealed class Relay(Action<long> handler) : IProgress<long>
    {
        public void Report(long value) => handler(value);
    }
}
