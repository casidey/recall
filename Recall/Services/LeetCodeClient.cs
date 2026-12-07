using System.Net.Http.Json;
using System.Text.Json;
using Recall.Models.Enums;

namespace Recall.Services;

/// <summary>Problem details from LeetCode.</summary>
public sealed record LeetCodeQuestion(string Slug, int? Number, string Title, Difficulty Difficulty, List<string> Tags, bool IsPaidOnly);

/// <summary>One accepted submission from a public profile.</summary>
public sealed record AcceptedSubmission(string Id, string Title, string Slug, DateTime SolvedAtUtc);

public sealed class LeetCodeException(string message) : Exception(message);

/// <summary>
/// Talks to LeetCode's public GraphQL endpoint. It is <b>unofficial</b>: it can change or rate-limit without notice,
/// so every caller treats a failure as "fill it in by hand".
/// </summary>
/// <remarks>Calls run on the server, so the browser's CORS rules don't apply. No LeetCode login is used.</remarks>
public sealed class LeetCodeClient(HttpClient http)
{
    public static readonly Uri Endpoint = new("https://leetcode.com/graphql/");

    /// <summary>LeetCode only shows the latest 20 accepted submissions without signing in.</summary>
    public const int RecentLimit = 20;

    private const string QuestionQuery = """
        query question($titleSlug: String!) {
          question(titleSlug: $titleSlug) { questionFrontendId title titleSlug difficulty isPaidOnly topicTags { name } }
        }
        """;

    private const string RecentAcceptedQuery = """
        query recentAc($username: String!, $limit: Int!) {
          recentAcSubmissionList(username: $username, limit: $limit) { id title titleSlug timestamp }
        }
        """;

    private const string UserQuery = "query user($username: String!) { matchedUser(username: $username) { username } }";

    /// <summary>Problem details, or null when LeetCode has no problem with that slug.</summary>
    public async Task<LeetCodeQuestion?> GetQuestionAsync(string slug, CancellationToken ct = default)
    {
        var data = await QueryAsync(QuestionQuery, new { titleSlug = slug }, ct);
        if (!data.TryGetProperty("question", out var q) || q.ValueKind != JsonValueKind.Object) return null;

        return new LeetCodeQuestion(
            Slug: q.GetProperty("titleSlug").GetString() ?? slug,
            Number: int.TryParse(q.GetProperty("questionFrontendId").GetString(), out var n) ? n : null,
            Title: q.GetProperty("title").GetString() ?? slug,
            Difficulty: Enum.TryParse<Difficulty>(q.GetProperty("difficulty").GetString(), true, out var d) ? d : Difficulty.Medium,
            Tags: q.GetProperty("topicTags").EnumerateArray().Select(t => t.GetProperty("name").GetString() ?? "").Where(t => t.Length > 0).ToList(),
            IsPaidOnly: q.TryGetProperty("isPaidOnly", out var paid) && paid.ValueKind == JsonValueKind.True);
    }

    /// <summary>The latest accepted submissions, newest first. Null when LeetCode returned no list (unknown or private user).</summary>
    public async Task<List<AcceptedSubmission>?> GetRecentAcceptedAsync(string username, CancellationToken ct = default)
    {
        var data = await QueryAsync(RecentAcceptedQuery, new { username, limit = RecentLimit }, ct);
        if (!data.TryGetProperty("recentAcSubmissionList", out var list) || list.ValueKind != JsonValueKind.Array) return null;

        return list.EnumerateArray()
            .Select(s => new AcceptedSubmission(
                Id: s.GetProperty("id").GetString() ?? "",
                Title: s.GetProperty("title").GetString() ?? "",
                Slug: s.GetProperty("titleSlug").GetString() ?? "",
                SolvedAtUtc: DateTimeOffset.FromUnixTimeSeconds(long.Parse(s.GetProperty("timestamp").GetString() ?? "0")).UtcDateTime))
            .Where(s => s.Slug.Length > 0)
            .OrderByDescending(s => s.SolvedAtUtc)
            .ToList();
    }

    public async Task<bool> UserExistsAsync(string username, CancellationToken ct = default)
    {
        var data = await QueryAsync(UserQuery, new { username }, ct);
        return data.TryGetProperty("matchedUser", out var u) && u.ValueKind == JsonValueKind.Object;
    }

    private async Task<JsonElement> QueryAsync(string query, object variables, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = JsonContent.Create(new { query, variables }),
        };
        request.Headers.Referrer = new Uri("https://leetcode.com/");

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, ct);
        }
        catch (HttpRequestException ex)
        {
            throw new LeetCodeException($"Couldn't reach LeetCode ({ex.Message}).");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new LeetCodeException($"LeetCode responded with {(int)response.StatusCode}. Try again later.");

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
            var root = doc.RootElement;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Array && errors.GetArrayLength() > 0)
                throw new LeetCodeException("LeetCode error: " + errors[0].GetProperty("message").GetString());

            return root.TryGetProperty("data", out var data) ? data.Clone() : default;
        }
    }
}
