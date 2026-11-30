using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using BearNecessities.Application.Interfaces;

namespace BearNecessities.Infrastructure.Services;

/// <summary>HMAC-signed photo links that expire after an hour; the key is derived from the JWT secret, so no new secret is needed.</summary>
public sealed class MediaPreviewLinks : IMediaPreviewLinks
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    // Keeps these signatures apart from anything else signed with the same secret
    private const string Purpose = "media-preview";

    private readonly byte[] _key;
    private readonly TimeProvider _clock;

    public MediaPreviewLinks(IOptions<JwtSettings> jwtSettings, TimeProvider clock)
    {
        _key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(jwtSettings.Value.SecretKey), Encoding.UTF8.GetBytes(Purpose));
        _clock = clock;
    }

    public string CreatePath(Guid mediaId)
    {
        var expires = _clock.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds();
        return $"/media/{mediaId}/content?expires={expires}&signature={Sign(mediaId, expires)}";
    }

    public bool IsValid(Guid mediaId, long? expires, string? signature)
    {
        if (expires is null || string.IsNullOrEmpty(signature)) return false;
        if (_clock.GetUtcNow().ToUnixTimeSeconds() > expires) return false;

        var expected = Encoding.ASCII.GetBytes(Sign(mediaId, expires.Value));
        return CryptographicOperations.FixedTimeEquals(expected, Encoding.ASCII.GetBytes(signature));
    }

    private string Sign(Guid mediaId, long expires)
    {
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{mediaId:N}:{expires}"));
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
