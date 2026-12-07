using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Recall.Models;

/// <summary>Per-user settings. One row per account, created by a database trigger on sign-up. Table: profiles.</summary>
[Table("profiles")]
public class Profile : BaseModel
{
    [PrimaryKey("user_id", true)]
    public Guid UserId { get; set; }

    [Column("leetcode_username")]
    public string? LeetCodeUsername { get; set; }

    /// <summary>Most reviews shown in one day. Extra due reviews wait for the following days.</summary>
    [Column("daily_cap")]
    public int DailyCap { get; set; } = 10;

    [Column("last_synced_at")]
    public DateTime? LastSyncedAt { get; set; }
}
