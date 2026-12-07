using Recall.Models.Enums;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Recall.Models;

/// <summary>
/// Shared cache of LeetCode problem details (the same for every user), so each problem is fetched from LeetCode once.
/// Table: lc_problems. Problem statements are never stored.
/// </summary>
[Table("lc_problems")]
public class LeetCodeProblem : BaseModel
{
    [PrimaryKey("slug", true)]
    public string Slug { get; set; } = string.Empty;

    [Column("number")]
    public int? Number { get; set; }

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("difficulty")]
    public Difficulty Difficulty { get; set; }

    [Column("lc_tags")]
    public List<string> LcTags { get; set; } = new();

    [Column("is_paid_only")]
    public bool IsPaidOnly { get; set; }

    [Column("fetched_at")]
    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;
}
