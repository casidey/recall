using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using Supabase.Postgrest.Converters;

namespace Recall.Models.Enums;

/// <summary>How a problem got into the library.</summary>
[JsonConverter(typeof(PostgrestStringEnumConverter))]
public enum ProblemSource
{
    [EnumMember(Value = "manual")] Manual,
    [EnumMember(Value = "leetcode")] LeetCode
}
