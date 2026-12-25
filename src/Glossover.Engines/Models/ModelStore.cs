using System.IO.Compression;
using System.Security.Cryptography;

namespace Glossover.Engines.Models;

/// <summary>Keeps model files on disk and downloads the missing ones.</summary>
public sealed class ModelStore(string folder, HttpClient http)
{
    private const string PartialFiles = "*.part";

    // A connection can stay open although nothing comes any more
    private static readonly TimeSpan LongestSilence = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan OldPartialFile = TimeSpan.FromDays(1);

    public string PathOf(ModelFile file) => Path.Combine(folder, file.Path);

    /// <summary>Whether the file is there and complete.</summary>
    public bool Has(ModelFile file) => new FileInfo(PathOf(file)) is { Exists: true } info && info.Length == file.Size;

    /// <summary>Downloads a file unless it is already there, and returns its path.</summary>
    /// <param name="progress">Receives the number of bytes downloaded so far.</param>
    /// <exception cref="InvalidDataException">The downloaded file has a different hash.</exception>
    /// <exception cref="HttpRequestException">There is no connection, or it was broken.</exception>
    public async Task<string> GetAsync(
        ModelFile file, IProgress<long>? progress = null, CancellationToken cancellationToken = default)
    {
        var path = PathOf(file);
        if (Has(file)) return path;
        if (file.Url.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Models can only be downloaded over HTTPS.", nameof(file));

        var target = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        DeleteAbandoned(target);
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
        while ((read = await ReadAsync(source, buffer, cancellationToken)) > 0)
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

    private static async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationToken cancellationToken)
    {
        using var silence = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        silence.CancelAfter(LongestSilence);
        try
        {
            return await source.ReadAsync(buffer, silence.Token);
        }
        catch (Exception e) when (e is IOException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException("The connection was broken.", e);
        }
    }

    // They stay when the app is closed or the computer is turned off during a download
    private static void DeleteAbandoned(DirectoryInfo folder)
    {
        foreach (var file in folder.EnumerateFiles(PartialFiles))
        {
            if (DateTime.UtcNow - file.LastWriteTimeUtc < OldPartialFile) continue;
            try
            {
                file.Delete();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    // Unlike Progress<T>, calls the handler at once and in order
    private sealed class Relay(Action<long> handler) : IProgress<long>
    {
        public void Report(long value) => handler(value);
    }
}
