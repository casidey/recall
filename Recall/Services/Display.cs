using Recall.Domain;
using Recall.Models.Enums;

namespace Recall.Services;

/// <summary>Turns values into the words and formats the pages show, so every page says the same thing.</summary>
public static class Display
{
    public static string RatingLabel(Rating r) => r.ToString();

    public static string RatingLabel(int? r) => r is >= 1 and <= 4 ? ((Rating)r.Value).ToString() : "—";

    public static string Plural(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";

    public static string RelativeDue(DateOnly due, DateOnly today)
    {
        var d = Dates.DaysBetween(today, due);
        return d switch
        {
            0 => "today",
            1 => "tomorrow",
            -1 => "1 day overdue",
            < 0 => $"{-d} days overdue",
            _ => $"in {d} days",
        };
    }

    public static string Duration(int? seconds)
    {
        if (seconds is not int s) return "—";
        if (s < 60) return "<1m";
        var m = (int)Math.Round(s / 60.0);
        return m < 60 ? $"{m}m" : $"{m / 60}h {m % 60:00}m";
    }

    public static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    public static string Day(DateOnly d) => d.ToString("ddd, MMM d");

    public static string LongDay(DateOnly d) => d.ToString("dddd, MMMM d");

    public static string ShortDay(DateOnly d) => d.ToString("MMM d");

    public static string Weekday(DateOnly d) => d.ToString("ddd");

    public static string Percent(double? v) => v is double x ? $"{Math.Round(x * 100)}%" : "—";

    public static string TimeAgo(DateTime utc)
    {
        var age = DateTime.UtcNow - utc.ToUniversalTime();
        if (age < TimeSpan.FromMinutes(1)) return "just now";
        if (age < TimeSpan.FromHours(1)) return Plural((int)age.TotalMinutes, "min") + " ago";
        if (age < TimeSpan.FromDays(1)) return Plural((int)age.TotalHours, "hour") + " ago";
        if (age < TimeSpan.FromDays(2)) return "yesterday";
        return Plural((int)age.TotalDays, "day") + " ago";
    }

    public static string DifficultyClass(Difficulty d) => d switch
    {
        Difficulty.Easy => "bg-emerald-50 text-emerald-700",
        Difficulty.Medium => "bg-amber-50 text-amber-700",
        _ => "bg-rose-50 text-rose-700",
    };

    public static string HeatClass(HeatLevel level) => level switch
    {
        HeatLevel.Weak => "bg-orange-700 text-white",
        HeatLevel.Shaky => "bg-orange-300 text-orange-950",
        HeatLevel.Okay => "bg-zinc-100 text-zinc-900",
        HeatLevel.Good => "bg-blue-300 text-blue-950",
        HeatLevel.Strong => "bg-blue-700 text-white",
        _ => "hatch text-zinc-600",
    };

    public static readonly string[] HintLabels = { "Pattern", "Key insight", "Structure" };
}
