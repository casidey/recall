using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using Supabase.Postgrest.Converters;

namespace Recall.Models.Enums;

/// <summary>LeetCode-style difficulty.</summary>
/// <remarks>Stored as text in Supabase. EnumMember gives the exact database value.</remarks>
[JsonConverter(typeof(PostgrestStringEnumConverter))]
public enum Difficulty
{
    [EnumMember(Value = "easy")] Easy,
    [EnumMember(Value = "medium")] Medium,
    [EnumMember(Value = "hard")] Hard
}
