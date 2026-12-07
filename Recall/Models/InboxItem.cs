using Recall.Models.Enums;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Recall.Models;

/// <summary>An accepted LeetCode submission waiting to be rated. Table: inbox_items.</summary>
[Table("inbox_items")]
public class InboxItem : BaseModel
{
    [PrimaryKey("id", true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Sent by the app (the background sync writes rows for many users).</summary>
    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("submission_id")]
    public string SubmissionId { get; set; } = string.Empty;

    [Column("slug")]
    public string Slug { get; set; } = string.Empty;

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("number")]
    public int? Number { get; set; }

    [Column("difficulty")]
    public Difficulty Difficulty { get; set; }

    /// <summary>LeetCode's own topic tag names, e.g. "Dynamic Programming".</summary>
    [Column("lc_tags")]
    public List<string> LcTags { get; set; } = new();

    [Column("solved_at")]
    public DateTime SolvedAt { get; set; }
}
