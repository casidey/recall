using System.Text.Json;
using Recall.Domain;
using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Services;

/// <summary>What a review did, so it can be shown and undone.</summary>
public sealed record ReviewOutcome(Review Review, Problem Before, Problem After, IReadOnlyList<string> Reasons);

/// <summary>
/// The signed-in user's library, held in memory for this browser tab, plus every action that changes it.
/// Each action saves to Supabase first and then updates memory, so the screen never shows unsaved data.
/// Pages read the lists and call the actions; <see cref="Changed"/> tells them to re-render.
/// </summary>
public sealed class RecallState(
    RecallRepository repo, AuthSession auth, UserClock clock, LeetCodeImporter importer, Supabase.Client db,
    ToastService toasts, ILogger<RecallState> log)
{
    public bool IsLoaded { get; private set; }
    public string? LoadError { get; private set; }

    public List<Problem> Problems { get; private set; } = new();
    public List<Review> Reviews { get; private set; } = new();
    public List<InboxItem> Inbox { get; private set; } = new();
    public Profile Profile { get; private set; } = new();

    public DateOnly Today => clock.Today;
    public TimeZoneInfo Zone => clock.Zone;

    public event Action? Changed;

    private Guid UserId => auth.UserId ?? throw new InvalidOperationException("Not signed in.");

    public async Task LoadAsync()
    {
        LoadError = null;
        try
        {
            var problems = repo.GetProblemsAsync();
            var reviews = repo.GetReviewsAsync();
            var inbox = repo.GetInboxAsync();
            var profile = repo.GetProfileAsync(UserId);
            await Task.WhenAll(problems, reviews, inbox, profile);

            Problems = problems.Result;
            Reviews = reviews.Result;
            Inbox = inbox.Result;
            Profile = profile.Result ?? new Profile { UserId = UserId };
            if (profile.Result is null) await repo.SaveProfileAsync(Profile);
            IsLoaded = true;
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Loading the library failed.");
            LoadError = ex.Message;
        }
        Changed?.Invoke();
    }

    public void Reset()
    {
        IsLoaded = false;
        Problems = new();
        Reviews = new();
        Inbox = new();
        Profile = new();
    }

    // ---------------- Queries used by several pages ----------------

    public Problem? Find(Guid id) => Problems.FirstOrDefault(p => p.Id == id);

    public DailyQueue Queue() => ReviewQueue.Build(Problems, Reviews, Today, Profile.DailyCap, Zone);

    public bool InLibrary(string slug) => Problems.Any(p => p.Slug == slug);

    // ---------------- Actions ----------------

    /// <summary>Records a review and reschedules the problem.</summary>
    public async Task<ReviewOutcome> LogReviewAsync(Guid problemId, Rating rating, int hintsUsed, int? seconds, string approach)
    {
        var before = Find(problemId) ?? throw new InvalidOperationException("Problem not found.");
        var now = DateTime.UtcNow;
        var result = Scheduler.Schedule(ScheduleState.Of(before), new Attempt(rating, hintsUsed, seconds, before.FirstSolveSeconds), Today);
        var review = new Review
        {
            ProblemId = problemId, ReviewedAt = now, RawRating = (int)rating, RatingValue = (int)result.Rating,
            HintsUsed = hintsUsed, Seconds = seconds, Approach = approach.Trim(),
        };
        var after = before.Clone();
        Scheduler.Apply(after, result, hintsUsed, now);

        await Save(async () =>
        {
            await repo.InsertReviewAsync(review);
            await repo.UpdateProblemAsync(after);
        });
        Replace(after);
        Reviews.Add(review);
        Changed?.Invoke();
        return new ReviewOutcome(review, before.Clone(), after, result.Reasons);
    }

    public async Task UndoReviewAsync(ReviewOutcome outcome)
    {
        await Save(async () =>
        {
            await repo.DeleteReviewAsync(outcome.Review.Id);
            await repo.UpdateProblemAsync(outcome.Before);
        });
        Replace(outcome.Before);
        Reviews.RemoveAll(r => r.Id == outcome.Review.Id);
        Changed?.Invoke();
    }

    /// <summary>Adds a new problem. The first solve counts as its first review and sets the first due date.</summary>
    public async Task<Problem> CreateProblemAsync(Problem draft, Rating confidence, int? seconds)
    {
        var now = DateTime.UtcNow;
        var p = draft.Clone();
        p.Id = Guid.NewGuid();
        p.CreatedAt = now;
        p.FirstSolveSeconds = seconds;
        var result = Scheduler.Schedule(ScheduleState.New, new Attempt(confidence, 0, seconds, null), Today);
        Scheduler.Apply(p, result, 0, now);
        var review = new Review { ProblemId = p.Id, ReviewedAt = now, RawRating = (int)confidence, RatingValue = (int)result.Rating, Seconds = seconds };

        await Save(async () =>
        {
            await repo.InsertProblemAsync(p);
            await repo.InsertReviewAsync(review);
        });
        Problems.Add(p);
        Reviews.Add(review);
        Changed?.Invoke();
        return p;
    }

    public async Task UpdateProblemAsync(Problem p)
    {
        await Save(() => repo.UpdateProblemAsync(p));
        Replace(p);
        Changed?.Invoke();
    }

    public async Task DeleteProblemAsync(Guid id)
    {
        await Save(() => repo.DeleteProblemAsync(id));
        Problems.RemoveAll(p => p.Id == id);
        Reviews.RemoveAll(r => r.ProblemId == id);
        Changed?.Invoke();
    }

    /// <summary>
    /// Rates an inbox item: a problem already in the library gets a review, a new one is added with this as its first solve.
    /// </summary>
    public async Task TriageInboxAsync(InboxItem item, Rating rating)
    {
        var existing = Problems.FirstOrDefault(p => p.Slug == item.Slug);
        if (existing is not null)
        {
            await LogReviewAsync(existing.Id, rating, 0, null, "");
        }
        else
        {
            var (structures, techniques) = Tags.MapLeetCode(item.LcTags);
            await CreateProblemAsync(new Problem
            {
                Number = item.Number, Title = item.Title, Slug = item.Slug, Url = LeetCodeSlug.Url(item.Slug), Difficulty = item.Difficulty,
                Structures = structures, Techniques = techniques, Source = ProblemSource.LeetCode,
            }, rating, null);
        }
        await DismissInboxAsync(item.Id);
    }

    public async Task DismissInboxAsync(Guid id)
    {
        await Save(() => repo.DeleteInboxItemAsync(id));
        Inbox.RemoveAll(i => i.Id == id);
        Changed?.Invoke();
    }

    public async Task SaveSettingsAsync(string? leetCodeUsername, int dailyCap)
    {
        var name = CleanUsername(leetCodeUsername);
        var changedUser = !string.Equals(name, Profile.LeetCodeUsername, StringComparison.OrdinalIgnoreCase);
        var updated = new Profile
        {
            UserId = UserId,
            LeetCodeUsername = name,
            DailyCap = Math.Clamp(dailyCap, 1, 200),
            LastSyncedAt = changedUser ? null : Profile.LastSyncedAt, // a new username starts with a fresh first sync
        };
        await Save(() => repo.SaveProfileAsync(updated));
        Profile = updated;
        Changed?.Invoke();
    }

    /// <summary>Problem details for the log form. Null when LeetCode can't be reached or has no such problem.</summary>
    public async Task<LeetCodeProblem?> LookUpLeetCodeAsync(string slug)
    {
        try
        {
            return await importer.ResolveAsync(db, slug);
        }
        catch (Exception ex)
        {
            log.LogInformation(ex, "LeetCode lookup failed for {Slug}.", slug);
            return null;
        }
    }

    /// <summary>Pulls new accepted LeetCode submissions into the inbox. Returns how many were added.</summary>
    public async Task<int> SyncLeetCodeAsync()
    {
        var added = await importer.SyncUserAsync(db, UserId);
        var inbox = repo.GetInboxAsync();
        var profile = repo.GetProfileAsync(UserId);
        await Task.WhenAll(inbox, profile);
        Inbox = inbox.Result;
        if (profile.Result is not null) Profile = profile.Result;
        Changed?.Invoke();
        return added;
    }

    /// <summary>Adds the sample library (32 real LeetCode problems with a made-up review history).</summary>
    public async Task LoadSampleLibraryAsync()
    {
        var sample = SampleLibrary.Build(Today, Zone, UserId);
        var slugs = Problems.Select(p => p.Slug).ToHashSet();
        var problems = sample.Problems.Where(p => !slugs.Contains(p.Slug)).ToList();
        var ids = problems.Select(p => p.Id).ToHashSet();
        var reviews = sample.Reviews.Where(r => ids.Contains(r.ProblemId)).ToList();

        await Save(async () =>
        {
            await repo.InsertManyAsync(problems);
            await repo.InsertManyAsync(reviews);
            await repo.InsertManyAsync(sample.Inbox.Where(i => !Inbox.Any(x => x.Slug == i.Slug)).ToList());
        });
        await LoadAsync();
    }

    /// <summary>Deletes every problem, review and inbox item. Settings stay.</summary>
    public async Task ClearLibraryAsync()
    {
        await Save(() => repo.DeleteLibraryAsync(UserId));
        Problems = new();
        Reviews = new();
        Inbox = new();
        Changed?.Invoke();
    }

    // ---------------- Backup ----------------

    public sealed record Backup(string App, int Version, DateTime ExportedAt, List<Problem> Problems, List<Review> Reviews);

    private static readonly JsonSerializerOptions BackupJson = new() { WriteIndented = true };

    public string ExportJson() => JsonSerializer.Serialize(new Backup("recall", 1, DateTime.UtcNow, Problems, Reviews), BackupJson);

    /// <summary>Replaces the library with a backup file's contents. Returns the number of problems restored.</summary>
    public async Task<int> ImportJsonAsync(string json)
    {
        var backup = JsonSerializer.Deserialize<Backup>(json, BackupJson);
        if (backup?.App != "recall" || backup.Problems is null || backup.Reviews is null)
            throw new InvalidDataException("This file is not a Recall backup.");

        var ids = backup.Problems.Select(p => p.Id).ToHashSet();
        var reviews = backup.Reviews.Where(r => ids.Contains(r.ProblemId)).ToList();
        await Save(async () =>
        {
            await repo.DeleteLibraryAsync(UserId);
            await repo.InsertManyAsync(backup.Problems);
            await repo.InsertManyAsync(reviews);
        });
        await LoadAsync();
        return backup.Problems.Count;
    }

    // ---------------- Helpers ----------------

    private void Replace(Problem p)
    {
        var i = Problems.FindIndex(x => x.Id == p.Id);
        if (i >= 0) Problems[i] = p;
    }

    /// <summary>Runs a save; on failure shows the error and rethrows so the page can stop.</summary>
    private async Task Save(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Save failed.");
            toasts.Error("Couldn't save: " + ex.Message);
            throw;
        }
    }

    /// <summary>Accepts "name", "@name" or a profile URL.</summary>
    public static string? CleanUsername(string? input)
    {
        var s = (input ?? "").Trim().TrimEnd('/');
        if (s.Contains("leetcode.com/", StringComparison.OrdinalIgnoreCase))
            s = s[(s.LastIndexOf('/') + 1)..];
        s = s.TrimStart('@');
        return s.Length == 0 ? null : s;
    }
}
