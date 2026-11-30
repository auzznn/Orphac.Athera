using System.Net;
using System.Net.Http.Json;
using Orphac.Athera.Api.Contracts;

namespace Orphac.Athera.IntegrationTests.Infrastructure;

public static class ManualJournalTestFlow
{
    public static async Task<JournalRequestDetailDto> SubmitAsync(
        HttpClient preparer,
        string financeBaseUrl,
        SubmitJournalRequestRequest request)
    {
        var response = await preparer.PostAsJsonAsync($"{financeBaseUrl}/journal-requests", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JournalRequestDetailDto>(TestAuthFlow.JsonOptions))!;
    }

    public static async Task<JournalDetailDto> SubmitAndApproveAsync(
        HttpClient preparer,
        HttpClient approver,
        string financeBaseUrl,
        SubmitJournalRequestRequest request)
    {
        var submitted = await SubmitAsync(preparer, financeBaseUrl, request);
        return await ApproveAsync(approver, financeBaseUrl, submitted.JournalRequestId);
    }

    public static async Task<JournalRequestDetailDto> SubmitReversalAsync(
        HttpClient preparer,
        string financeBaseUrl,
        Guid journalId,
        DateOnly reversalPostingDate,
        string reason)
    {
        var response = await preparer.PostAsJsonAsync(
            $"{financeBaseUrl}/journals/{journalId:D}/reversal-requests",
            new SubmitJournalReversalRequest(reversalPostingDate, reason));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JournalRequestDetailDto>(TestAuthFlow.JsonOptions))!;
    }

    public static async Task<JournalDetailDto> ApproveAsync(
        HttpClient approver,
        string financeBaseUrl,
        Guid journalRequestId)
    {
        var response = await approver.PostAsJsonAsync(
            $"{financeBaseUrl}/journal-requests/{journalRequestId:D}/decision",
            new DecideJournalRequestRequest("APPROVED", null));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var decided = (await response.Content.ReadFromJsonAsync<JournalRequestDetailDto>(TestAuthFlow.JsonOptions))!;
        Assert.NotNull(decided.PostedJournalId);

        var journal = await approver.GetFromJsonAsync<JournalDetailDto>(
            $"{financeBaseUrl}/journals/{decided.PostedJournalId.Value:D}",
            TestAuthFlow.JsonOptions);
        Assert.NotNull(journal);
        return journal;
    }
}
