using System.Security.Cryptography;

namespace Glossover.Services;

/// <summary>
/// Keeps the keys of online services out of the settings in a readable form. Windows encrypts them
/// for the user. Other systems get a random key in a file that only the user can read.
/// </summary>
internal static class KeyProtection
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private static readonly string KeyPath = Path.Combine(Settings.DefaultFolder, "online.key");

    public static byte[] Protect(byte[] data, byte[] purpose)
    {
        if (OperatingSystem.IsWindows()) return ProtectedData.Protect(data, purpose, DataProtectionScope.CurrentUser);

        var result = new byte[NonceSize + TagSize + data.Length];
        var nonce = result.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var cipher = new AesGcm(ReadKey() ?? CreateKey(), TagSize);
        cipher.Encrypt(nonce, data, result.AsSpan(NonceSize + TagSize), result.AsSpan(NonceSize, TagSize), purpose);
        return result;
    }

    /// <exception cref="CryptographicException">The data is damaged or was made for something else.</exception>
    public static byte[] Unprotect(byte[] data, byte[] purpose)
    {
        if (OperatingSystem.IsWindows()) return ProtectedData.Unprotect(data, purpose, DataProtectionScope.CurrentUser);

        if (data.Length < NonceSize + TagSize || ReadKey() is not { } key) throw new CryptographicException();
        var result = new byte[data.Length - NonceSize - TagSize];
        using var cipher = new AesGcm(key, TagSize);
        cipher.Decrypt(
            data.AsSpan(0, NonceSize), data.AsSpan(NonceSize + TagSize), data.AsSpan(NonceSize, TagSize), result, purpose);
        return result;
    }

    private static byte[]? ReadKey()
    {
        try
        {
            return File.ReadAllBytes(KeyPath) is { Length: KeySize } key ? key : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static byte[] CreateKey()
    {
        var key = RandomNumberGenerator.GetBytes(KeySize);
        Directory.CreateDirectory(Settings.DefaultFolder);
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.Write };
        if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        using var file = new FileStream(KeyPath, options);
        file.Write(key);
        return key;
    }
}
