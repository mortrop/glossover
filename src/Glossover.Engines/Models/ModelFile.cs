namespace Glossover.Engines.Models;

/// <summary>A file to download. The hash is checked, so the host does not have to be trusted.</summary>
/// <param name="Path">Where to keep it, relative to the models folder.</param>
/// <param name="Url">Where to get it from. Files ending with .gz are unpacked.</param>
/// <param name="Size">Size in bytes, after unpacking.</param>
/// <param name="Sha256">Expected hash in hex, after unpacking.</param>
public sealed record ModelFile(string Path, Uri Url, long Size, string Sha256);
