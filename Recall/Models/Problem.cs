using System.Text.Json.Serialization;
using Recall.Models.Enums;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Recall.Models;

/// <summary>
/// A solved problem in a user's library, together with its review schedule. Table: problems.
/// </summary>
/// <remarks>
/// user_id is filled in by the database (default auth.uid()), so the app never sends it.
/// Properties without [Column] must be [JsonIgnore], or Supabase would try to save them as columns.
/// </remarks>
[Table("problems")]
public class Problem : BaseModel
{
    [PrimaryKey("id", true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("user_id", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public Guid UserId { get; set; }

    /// <summary>LeetCode's problem number, e.g. 322 for Coin Change. Empty for problems from other sites.</summary>
    [Column("number")]
    public int? Number { get; set; }

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>The LeetCode URL slug, e.g. "coin-change". Used to match inbox items to library problems.</summary>
    [Column("slug")]
    public string? Slug { get; set; }

    [Column("url")]
    public string? Url { get; set; }

    [Column("difficulty")]
    public Difficulty Difficulty { get; set; } = Difficulty.Medium;

    /// <summary>What the data is: Array, Tree, Graph…</summary>
    [Column("structures")]
    public List<string> Structures { get; set; } = new();

    /// <summary>How it is solved: Dynamic programming, Sliding window…</summary>
    [Column("techniques")]
    public List<string> Techniques { get; set; } = new();

    [Column("notes")]
    public string Notes { get; set; } = string.Empty;

    /// <summary>Up to three hints written by the user: pattern → key insight → structure.</summary>
    [Column("hints")]
    public List<string> Hints { get; set; } = new();

    [Column("first_solve_seconds")]
    public int? FirstSolveSeconds { get; set; }

    [Column("source")]
    public ProblemSource Source { get; set; } = ProblemSource.Manual;

    [Column("created_at", ignoreOnUpdate: true)]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // ---- Schedule (see Domain/Scheduler.cs) ----

    [Column("ease")]
    public double Ease { get; set; } = 2.5;

    [Column("interval_days")]
    public int IntervalDays { get; set; }

    /// <summary>The user's local calendar date the problem is next due (a date column, time part unused).</summary>
    [Column("due_date")]
    public DateTime DueDate { get; set; }

    [Column("reps")]
    public int Reps { get; set; }

    [Column("lapses")]
    public int Lapses { get; set; }

    [Column("last_rating")]
    public int? LastRating { get; set; }

    [Column("last_hints_used")]
    public int? LastHintsUsed { get; set; }

    [Column("last_reviewed_at")]
    public DateTime? LastReviewedAt { get; set; }

    /// <summary><see cref="DueDate"/> as a date.</summary>
    [JsonIgnore]
    public DateOnly DueOn
    {
        get => DateOnly.FromDateTime(DueDate);
        set => DueDate = value.ToDateTime(TimeOnly.MinValue);
    }

    /// <summary>Technique and structure tags together.</summary>
    [JsonIgnore]
    public IEnumerable<string> AllTags => Techniques.Concat(Structures);

    /// <summary>A copy that can be edited without touching the original (used by the edit form and undo).</summary>
    public Problem Clone() => new()
    {
        Id = Id, UserId = UserId, Number = Number, Title = Title, Slug = Slug, Url = Url, Difficulty = Difficulty,
        Structures = new(Structures), Techniques = new(Techniques), Notes = Notes, Hints = new(Hints),
        FirstSolveSeconds = FirstSolveSeconds, Source = Source, CreatedAt = CreatedAt,
        Ease = Ease, IntervalDays = IntervalDays, DueDate = DueDate, Reps = Reps, Lapses = Lapses,
        LastRating = LastRating, LastHintsUsed = LastHintsUsed, LastReviewedAt = LastReviewedAt,
    };
}
