using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Orphac.Athera.Api.Contracts;

namespace Orphac.Athera.Api.Security;

public sealed class AssistantOptions
{
    public string? ServiceUrl { get; set; }
    public string? ServiceKey { get; set; }
    public int TimeoutSeconds { get; set; } = 240;

    public bool Enabled => !string.IsNullOrWhiteSpace(ServiceUrl);
}

public enum AssistantServiceCallStatus
{
    Succeeded,
    StepLimitExceeded,
    ModelUnavailable,
    RunTimeout,
    ServiceUnavailable,
    ServiceTimeout
}

public sealed record AssistantServiceCallResult(
    AssistantServiceCallStatus Status,
    AssistantServiceRunResponse? Response);

public sealed class AssistantServiceClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _httpClient;

    public AssistantServiceClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AssistantServiceCallResult> RunAsync(AssistantServiceRunRequest request, CancellationToken ct)
    {
        using var response = await _httpClient.PostAsJsonAsync("v1/runs", request, JsonOptions, ct);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var payload = await response.Content.ReadFromJsonAsync<AssistantServiceRunResponse>(JsonOptions, ct);
            return payload is null
                ? new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceUnavailable, null)
                : new AssistantServiceCallResult(AssistantServiceCallStatus.Succeeded, payload);
        }

        var errorCode = await ReadErrorCodeAsync(response, ct);
        if (response.StatusCode == HttpStatusCode.UnprocessableEntity && errorCode == "step_limit_exceeded")
        {
            return new AssistantServiceCallResult(AssistantServiceCallStatus.StepLimitExceeded, null);
        }

        if (response.StatusCode == HttpStatusCode.ServiceUnavailable && errorCode == "model_unavailable")
        {
            return new AssistantServiceCallResult(AssistantServiceCallStatus.ModelUnavailable, null);
        }

        if (response.StatusCode == HttpStatusCode.GatewayTimeout && errorCode == "run_timeout")
        {
            return new AssistantServiceCallResult(AssistantServiceCallStatus.RunTimeout, null);
        }

        return new AssistantServiceCallResult(
            response.StatusCode == HttpStatusCode.GatewayTimeout
                ? AssistantServiceCallStatus.ServiceTimeout
                : AssistantServiceCallStatus.ServiceUnavailable,
            null);
    }

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var payload = await response.Content.ReadFromJsonAsync<AssistantServiceErrorResponse>(JsonOptions, ct);
            return payload?.ErrorCode;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
