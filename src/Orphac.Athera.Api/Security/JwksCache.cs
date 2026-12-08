using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Orphac.Athera.Api.Security;

/// <summary>
/// Cached JWKS key material for the access-proxy assertion. Keys are fetched
/// through IHttpClientFactory, cached for one hour, and refetched on an unknown
/// kid at most once per minute so key rotation does not open a fetch flood.
/// </summary>
public sealed class JwksCache(IHttpClientFactory httpClientFactory, TimeProvider clock)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromHours(1);
    private static readonly TimeSpan UnknownKidRefetchInterval = TimeSpan.FromMinutes(1);

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly TimeProvider _clock = clock;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IReadOnlyDictionary<string, SecurityKey> _keys = new Dictionary<string, SecurityKey>();
    private DateTimeOffset _fetchedAt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastRefetchAttempt = DateTimeOffset.MinValue;

    public async Task<SecurityKey?> ResolveAsync(string jwksUrl, string? kid, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        if (now - _fetchedAt > Ttl)
        {
            await RefreshAsync(jwksUrl, now, ct);
        }

        if (kid is not null && _keys.TryGetValue(kid, out var key))
        {
            return key;
        }

        // Unknown kid: the proxy may have rotated; refetch at most once per minute.
        if (now - _lastRefetchAttempt > UnknownKidRefetchInterval)
        {
            await RefreshAsync(jwksUrl, now, ct);
        }

        return kid is not null && _keys.TryGetValue(kid, out var refreshed) ? refreshed : null;
    }

    private async Task RefreshAsync(string jwksUrl, DateTimeOffset now, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (now - _lastRefetchAttempt < UnknownKidRefetchInterval && _fetchedAt != DateTimeOffset.MinValue && now - _fetchedAt <= Ttl)
            {
                return;
            }

            _lastRefetchAttempt = now;
            var client = _httpClientFactory.CreateClient(nameof(JwksCache));
            using var document = JsonDocument.Parse(await client.GetStringAsync(jwksUrl, ct));
            var keys = new Dictionary<string, SecurityKey>();
            foreach (var element in document.RootElement.GetProperty("keys").EnumerateArray())
            {
                var jwk = JsonWebKey.Create(element.GetRawText());
                if (jwk.Kid is not null)
                {
                    keys[jwk.Kid] = jwk;
                }
            }

            _keys = keys;
            _fetchedAt = now;
        }
        finally
        {
            _gate.Release();
        }
    }
}
