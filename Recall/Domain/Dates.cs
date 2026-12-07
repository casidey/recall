namespace Recall.Domain;

/// <summary>Converts stored UTC times to the user's calendar dates.</summary>
public static class Dates
{
    public static DateOnly LocalDate(DateTime utc, TimeZoneInfo zone)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.ToUniversalTime(), DateTimeKind.Utc), zone));

    public static DateOnly Today(TimeZoneInfo zone) => LocalDate(DateTime.UtcNow, zone);

    /// <summary>Whole days from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static int DaysBetween(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber;
}
