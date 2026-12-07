using System.Text.Json.Serialization;
using Recall.Models.Enums;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Recall.Models;

/// <summary>One attempt at a problem. The first solve counts as one. Table: reviews.</summary>
[Table("reviews")]
public class Review : BaseModel
{
    [PrimaryKey("id", true)]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Column("user_id", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public Guid UserId { get; set; }

    [Column("problem_id")]
    public Guid ProblemId { get; set; }

    [Column("reviewed_at")]
    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;

    /// <summary>The rating the user clicked (1 to 4).</summary>
    [Column("raw_rating")]
    public int RawRating { get; set; }

    /// <summary>The rating used for scheduling, after the hint and time caps (1 to 4).</summary>
    [Column("rating")]
    public int RatingValue { get; set; }

    [Column("hints_used")]
    public int HintsUsed { get; set; }

    [Column("seconds")]
    public int? Seconds { get; set; }

    /// <summary>What the user wrote before opening any hint.</summary>
    [Column("approach")]
    public string Approach { get; set; } = string.Empty;

    [JsonIgnore]
    public Rating Effective => (Rating)RatingValue;

    [JsonIgnore]
    public Rating Clicked => (Rating)RawRating;
}
