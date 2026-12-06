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

    public async Task<AssistantServiceCallResult> RunAsync(
        AssistantServiceRunRequest request,
        CancellationToken ct,
        Func<string, object?, CancellationToken, Task>? emit = null)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "v1/runs")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        if (emit is not null)
        {
            message.Headers.Accept.ParseAdd("text/event-stream");
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(_httpClient.Timeout);
        var token = timeout.Token;
        using var response = await _httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, token);
        if (emit is not null && response.Content.Headers.ContentType?.MediaType == "text/event-stream")
        {
            using var reader = new StreamReader(await response.Content.ReadAsStreamAsync(token));
            var textLength = 0;
            while (await reader.ReadLineAsync(token) is { } line)
            {
                if (!line.StartsWith("data: ", StringComparison.Ordinal))
                {
                    if (line.StartsWith(':'))
                    {
                        await emit("keepalive", null, token);
                    }
                    continue;
                }

                if (line.Length > _httpClient.MaxResponseContentBufferSize)
                {
                    return new(AssistantServiceCallStatus.ServiceUnavailable, null);
                }
                using var document = JsonDocument.Parse(line.AsMemory(6));
                var root = document.RootElement;
                var data = root.GetProperty("data");
                switch (root.GetProperty("type").GetString())
                {
                    case "text" when data.GetString() is { Length: > 0 } text && text.Length <= 20_000 - textLength:
                        textLength += text.Length;
                        await emit("text", text, token);
                        break;
                    case "reset":
                        textLength = 0;
                        await emit("reset", null, token);
                        break;
                    case "completed":
                        return new(AssistantServiceCallStatus.Succeeded, data.Deserialize<AssistantServiceRunResponse>(JsonOptions));
                    case "error":
                        return new(MapError(data.GetString()), null);
                }
            }
            return new(AssistantServiceCallStatus.ServiceUnavailable, null);
        }

        await response.Content.LoadIntoBufferAsync(_httpClient.MaxResponseContentBufferSize, token);
        if (response.StatusCode == HttpStatusCode.OK)
        {
            var payload = await response.Content.ReadFromJsonAsync<AssistantServiceRunResponse>(JsonOptions, token);
            return payload is null
                ? new AssistantServiceCallResult(AssistantServiceCallStatus.ServiceUnavailable, null)
                : new AssistantServiceCallResult(AssistantServiceCallStatus.Succeeded, payload);
        }

        var errorCode = await ReadErrorCodeAsync(response, token);
        return new AssistantServiceCallResult(
            (response.StatusCode, errorCode) switch
            {
                (HttpStatusCode.UnprocessableEntity, "step_limit_exceeded") => AssistantServiceCallStatus.StepLimitExceeded,
                (HttpStatusCode.ServiceUnavailable, "model_unavailable") => AssistantServiceCallStatus.ModelUnavailable,
                (HttpStatusCode.GatewayTimeout, "run_timeout") => AssistantServiceCallStatus.RunTimeout,
                (HttpStatusCode.GatewayTimeout, _) => AssistantServiceCallStatus.ServiceTimeout,
                _ => AssistantServiceCallStatus.ServiceUnavailable
            },
            null);
    }

    private static AssistantServiceCallStatus MapError(string? code) => code switch
    {
        "step_limit_exceeded" => AssistantServiceCallStatus.StepLimitExceeded,
        "model_unavailable" => AssistantServiceCallStatus.ModelUnavailable,
        "run_timeout" => AssistantServiceCallStatus.RunTimeout,
        _ => AssistantServiceCallStatus.ServiceUnavailable
    };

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
