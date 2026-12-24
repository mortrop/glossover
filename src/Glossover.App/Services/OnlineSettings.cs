using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Glossover.Engines.Translation;

namespace Glossover.App.Services;

/// <summary>What the user entered for one service.</summary>
/// <param name="Address">Beginning of the address of the service.</param>
/// <param name="Model">Name of the model.</param>
/// <param name="ProtectedKey">The key, encrypted by Windows for this user and this address.</param>
public sealed record OnlineAccount(string Address, string Model, string? ProtectedKey = null)
{
    /// <summary>The address, or null when it is wrong or not encrypted.</summary>
    [JsonIgnore]
    public Uri? Uri => Uri.TryCreate(Address, UriKind.Absolute, out var uri) && OnlineModel.IsSafe(uri) ? uri : null;

    /// <summary>The key, or null when there is none or it was saved for another address.</summary>
    /// <remarks>Not a property, so that it is never saved or printed with the others.</remarks>
    public string? ReadKey()
    {
        if (ProtectedKey is null || Uri is not { } address) return null;
        try
        {
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(
                Convert.FromBase64String(ProtectedKey), PurposeOf(address), DataProtectionScope.CurrentUser));
        }
        catch (Exception e) when (e is CryptographicException or FormatException)
        {
            return null;
        }
    }

    /// <summary>Encrypts a new key. An empty one removes the key.</summary>
    public OnlineAccount WithKey(string key) => this with
    {
        ProtectedKey = key.Trim() is { Length: > 0 } text && Uri is { } address
            ? Convert.ToBase64String(ProtectedData.Protect(
                Encoding.UTF8.GetBytes(text), PurposeOf(address), DataProtectionScope.CurrentUser))
            : null,
    };

    // Ties a key to the server, so that it is never sent to another one after the address was changed
    private static byte[] PurposeOf(Uri address) => Encoding.UTF8.GetBytes(address.GetLeftPart(UriPartial.Authority));
}

/// <summary>What the user chose about online translation.</summary>
public sealed record OnlineSettings
{
    public const long DefaultLimit = 1_000_000;

    /// <summary>Off until the user turns it on.</summary>
    public bool IsEnabled { get; init; }

    public string Service { get; init; } = OnlineService.All[0].Name;

    /// <summary>Tokens to use in one month, or null for no limit.</summary>
    public long? MonthlyLimit { get; init; } = DefaultLimit;

    /// <summary>Every service has its own model and key.</summary>
    public Dictionary<string, OnlineAccount> Accounts { get; init; } = [];

    [JsonIgnore]
    public OnlineAccount Account
    {
        get
        {
            var service = OnlineService.Find(Service);
            var account = Accounts.GetValueOrDefault(Service) ?? new OnlineAccount(service.Address, service.Model);
            return service.HasFixedAddress ? account with { Address = service.Address } : account;
        }
    }

    public OnlineSettings With(OnlineAccount account) =>
        this with { Accounts = new(Accounts) { [Service] = account } };
}
