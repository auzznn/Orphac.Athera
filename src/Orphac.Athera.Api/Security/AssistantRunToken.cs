using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;

namespace Orphac.Athera.Api.Security;

public sealed record AssistantRunTokenPayload(
    Guid RunId,
    Guid ActorUserId,
    Guid TenantId,
    Guid EntityId);

public sealed class AssistantRunToken
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ITimeLimitedDataProtector _protector;

    public AssistantRunToken(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("Athera.AssistantRun.v1").ToTimeLimitedDataProtector();
    }

    public string Protect(AssistantRunTokenPayload payload, TimeSpan lifetime)
    {
        if (payload.RunId == Guid.Empty || payload.ActorUserId == Guid.Empty || payload.TenantId == Guid.Empty || payload.EntityId == Guid.Empty)
        {
            throw new ArgumentException("Assistant run token ids must not be empty.", nameof(payload));
        }

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Assistant run token lifetime must be positive.");
        }

        return _protector.Protect(JsonSerializer.Serialize(payload, JsonOptions), lifetime);
    }

    public bool TryUnprotect(string protectedToken, out AssistantRunTokenPayload? payload)
    {
        payload = null;
        try
        {
            var json = _protector.Unprotect(protectedToken, out _);
            var parsed = JsonSerializer.Deserialize<AssistantRunTokenPayload>(json, JsonOptions);
            if (parsed is null
                || parsed.RunId == Guid.Empty
                || parsed.ActorUserId == Guid.Empty
                || parsed.TenantId == Guid.Empty
                || parsed.EntityId == Guid.Empty)
            {
                return false;
            }

            payload = parsed;
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
