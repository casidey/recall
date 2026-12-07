using System.Net;
using System.Text;
using Recall.Models.Enums;
using Recall.Services;

namespace Recall.Tests;

/// <summary>Parses responses shaped like LeetCode's GraphQL answers (no network).</summary>
public class LeetCodeClientTests
{
    private sealed class FakeHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }

    [Fact]
    public async Task ReadsAQuestion()
    {
        var handler = new FakeHandler("""
            {"data":{"question":{"questionFrontendId":"322","title":"Coin Change","titleSlug":"coin-change","difficulty":"Medium","isPaidOnly":false,
              "topicTags":[{"name":"Array"},{"name":"Dynamic Programming"},{"name":"Breadth-First Search"}]}}}
            """);
        var q = await new LeetCodeClient(new HttpClient(handler)).GetQuestionAsync("coin-change");

        Assert.NotNull(q);
        Assert.Equal(322, q!.Number);
        Assert.Equal(Difficulty.Medium, q.Difficulty);
        Assert.Equal(new[] { "Array", "Dynamic Programming", "Breadth-First Search" }, q.Tags);
        Assert.Contains("\"titleSlug\":\"coin-change\"", handler.LastBody);
    }

    [Fact]
    public async Task UnknownSlugGivesNull()
    {
        var q = await new LeetCodeClient(new HttpClient(new FakeHandler("""{"data":{"question":null}}"""))).GetQuestionAsync("nope");
        Assert.Null(q);
    }

    [Fact]
    public async Task ReadsRecentAcceptedNewestFirst()
    {
        var handler = new FakeHandler("""
            {"data":{"recentAcSubmissionList":[
              {"id":"1","title":"Two Sum","titleSlug":"two-sum","timestamp":"1764500000"},
              {"id":"2","title":"Coin Change","titleSlug":"coin-change","timestamp":"1764600000"}]}}
            """);
        var list = await new LeetCodeClient(new HttpClient(handler)).GetRecentAcceptedAsync("someone");

        Assert.NotNull(list);
        Assert.Equal("coin-change", list![0].Slug);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1764600000).UtcDateTime, list[0].SolvedAtUtc);
    }

    [Fact]
    public async Task GraphQlErrorsBecomeLeetCodeExceptions()
    {
        var client = new LeetCodeClient(new HttpClient(new FakeHandler("""{"errors":[{"message":"rate limited"}]}""")));
        var ex = await Record(() => client.GetQuestionAsync("x"));
        Assert.True(ex is LeetCodeException);
        Assert.Contains("rate limited", ex!.Message);
    }

    [Fact]
    public async Task HttpFailuresBecomeLeetCodeExceptions()
    {
        var client = new LeetCodeClient(new HttpClient(new FakeHandler("{}", HttpStatusCode.TooManyRequests)));
        Assert.True(await Record(() => client.GetRecentAcceptedAsync("x")) is LeetCodeException);
    }

    [Fact]
    public void CleansUsernames()
    {
        Assert.Equal("casidey", RecallState.CleanUsername("@casidey"));
        Assert.Equal("casidey", RecallState.CleanUsername("https://leetcode.com/u/casidey/"));
        Assert.Null(RecallState.CleanUsername("   "));
    }

    private static async Task<Exception?> Record(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }
}
