using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace TownOfUs.Networking.LobbyCodes;

// Steam's searchable lobby metadata is public, even for an invisible lobby.
// Keep both the chosen name and the actual MEU game ID out of the clear text.
internal sealed class LobbyAlias
{
    internal const int MaxLength = 12;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int PayloadSize = NonceSize + sizeof(int) + TagSize;
    private readonly byte[] _key;

    private LobbyAlias(string name)
    {
        Name = name;
        var material = Rfc2898DeriveBytes.Pbkdf2(name, Encoding.ASCII.GetBytes("LilWind/MEU/v1"),
            100_000, HashAlgorithmName.SHA256, 32);
        Token = Convert.ToHexString(material.AsSpan(0, 16));
        _key = material[16..];
    }

    internal string Name { get; }
    internal string Token { get; }

    internal static LobbyAlias? Parse(string? input)
    {
        var name = Normalize(input);
        return name == null ? null : new LobbyAlias(name);
    }

    internal static string? Normalize(string? input)
    {
        var name = input?.Trim();
        if (name is not { Length: >= 3 and <= MaxLength } ||
            name.Any(c => c is not (>= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9')))
        {
            return null;
        }

        return name.ToUpperInvariant();
    }

    internal static bool IsModdedEu(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return false;
        var url = address.Contains("://", StringComparison.Ordinal) ? address : $"https://{address}";
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
               uri.UserInfo.Length == 0 && uri.Host is "au-eu.duikbo.at" or "au-eu.aumods.us";
    }

    internal string Seal(ulong lobbyId, int gameId)
    {
        Span<byte> payload = stackalloc byte[PayloadSize];
        Span<byte> plaintext = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(plaintext, gameId);
        RandomNumberGenerator.Fill(payload[..NonceSize]);
        using var aes = new AesGcm(_key);
        aes.Encrypt(payload[..NonceSize], plaintext, payload.Slice(NonceSize, sizeof(int)), payload[^TagSize..],
            BitConverter.GetBytes(lobbyId));
        return Convert.ToBase64String(payload);
    }

    internal bool TryOpen(ulong lobbyId, string? value, out int gameId)
    {
        gameId = 0;
        Span<byte> payload = stackalloc byte[PayloadSize];
        if (value is null || !Convert.TryFromBase64String(value, payload, out var size) || size != PayloadSize)
        {
            return false;
        }

        try
        {
            Span<byte> plaintext = stackalloc byte[sizeof(int)];
            using var aes = new AesGcm(_key);
            aes.Decrypt(payload[..NonceSize], payload.Slice(NonceSize, sizeof(int)), payload[^TagSize..], plaintext,
                BitConverter.GetBytes(lobbyId));
            gameId = BinaryPrimitives.ReadInt32LittleEndian(plaintext);
            return gameId is not (0 or -1);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }
}
