using Recall.Models;
using static Supabase.Postgrest.Constants;

namespace Recall.Services;

/// <summary>
/// Turns LeetCode data into Recall rows: problem details (cached for everyone in lc_problems) and
/// new accepted submissions (into a user's inbox_items). Used by the app and by the background sync.
/// </summary>
public sealed class LeetCodeImporter(LeetCodeClient leetCode, ILogger<LeetCodeImporter> log)
{
    private static readonly TimeSpan CacheAge = TimeSpan.FromDays(30);

    /// <summary>Problem details from the shared cache when fresh, otherwise from LeetCode. Null when not found.</summary>
    public async Task<LeetCodeProblem?> ResolveAsync(Supabase.Client db, string slug, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow - CacheAge;
        var cached = await db.From<LeetCodeProblem>()
            .Filter("slug", Operator.Equals, slug)
            .Filter("fetched_at", Operator.GreaterThanOrEqual, since.ToString("o"))
            .Get(ct);
        if (cached.Models.FirstOrDefault() is { } hit) return hit;

        var q = await leetCode.GetQuestionAsync(slug, ct);
        if (q is null) return null;

        var row = new LeetCodeProblem
        {
            Slug = q.Slug, Number = q.Number, Title = q.Title, Difficulty = q.Difficulty,
            LcTags = q.Tags, IsPaidOnly = q.IsPaidOnly, FetchedAt = DateTime.UtcNow,
        };
        try
        {
            await db.From<LeetCodeProblem>().Upsert(row, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            log.LogDebug(ex, "Could not cache LeetCode problem {Slug}.", slug); // the import still works without the cache
        }
        return row;
    }

    /// <summary>
    /// Pulls new accepted submissions for one user into their inbox. Returns how many were added.
    /// </summary>
    /// <remarks>
    /// On the very first sync, recent solves of problems already in the library are skipped, so old solves don't become reviews.
    /// After that, re-solving a tracked problem lands in the inbox, and rating it logs a review.
    /// </remarks>
    public async Task<int> SyncUserAsync(Supabase.Client db, Guid userId, CancellationToken ct = default)
    {
        var id = userId.ToString();
        var profile = (await db.From<Profile>().Filter("user_id", Operator.Equals, id).Get(ct)).Models.FirstOrDefault();
        var username = profile?.LeetCodeUsername?.Trim();
        if (string.IsNullOrEmpty(username))
            throw new LeetCodeException("Link your LeetCode username in Settings first.");

        var recent = await leetCode.GetRecentAcceptedAsync(username, ct);
        if (recent is null)
        {
            if (!await leetCode.UserExistsAsync(username, ct))
                throw new LeetCodeException($"LeetCode user \"{username}\" was not found.");
            throw new LeetCodeException("LeetCode did not return recent submissions. Is the profile public?");
        }

        var firstSync = profile!.LastSyncedAt is null;
        var since = profile.LastSyncedAt ?? DateTime.MinValue;

        var library = (await db.From<Problem>().Filter("user_id", Operator.Equals, id).Get(ct)).Models
            .Select(p => p.Slug).Where(s => s is not null).ToHashSet();
        var inInbox = (await db.From<InboxItem>().Filter("user_id", Operator.Equals, id).Get(ct)).Models
            .Select(i => i.Slug).ToHashSet();

        var seen = new HashSet<string>();
        var fresh = recent
            .Where(s => s.SolvedAtUtc > since.ToUniversalTime())
            .Where(s =>
            {
                if (inInbox.Contains(s.Slug) || !seen.Add(s.Slug)) return false;
                return !(firstSync && library.Contains(s.Slug));
            })
            .ToList();

        var rows = new List<InboxItem>();
        foreach (var s in fresh)
        {
            LeetCodeProblem? meta = null;
            try
            {
                meta = await ResolveAsync(db, s.Slug, ct);
            }
            catch (Exception ex)
            {
                log.LogInformation(ex, "No details for {Slug}; adding it with the title only.", s.Slug);
            }
            rows.Add(new InboxItem
            {
                UserId = userId,
                SubmissionId = s.Id,
                Slug = s.Slug,
                Title = meta?.Title ?? s.Title,
                Number = meta?.Number,
                Difficulty = meta?.Difficulty ?? Models.Enums.Difficulty.Medium,
                LcTags = meta?.LcTags ?? new List<string>(),
                SolvedAt = s.SolvedAtUtc,
            });
            await Task.Delay(250, ct); // be gentle with LeetCode
        }

        if (rows.Count > 0)
            await db.From<InboxItem>().Insert(rows, cancellationToken: ct);

        profile.LastSyncedAt = DateTime.UtcNow;
        await db.From<Profile>().Upsert(profile, cancellationToken: ct);
        return rows.Count;
    }
}
