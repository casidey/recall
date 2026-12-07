using Microsoft.JSInterop;
using Recall.Domain;

namespace Recall.Services;

/// <summary>
/// The user's time zone and "today". The app runs on the server, so the browser tells us its time zone once per visit.
/// Due dates are calendar dates in this zone.
/// </summary>
public sealed class UserClock(IJSRuntime js, ILogger<UserClock> log)
{
    public TimeZoneInfo Zone { get; private set; } = TimeZoneInfo.Local;

    public DateOnly Today => Dates.Today(Zone);

    public async Task InitializeAsync()
    {
        try
        {
            var id = await js.InvokeAsync<string>("recall.timeZone");
            if (!string.IsNullOrWhiteSpace(id))
                Zone = TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException or JSException)
        {
            log.LogWarning(ex, "Could not read the browser time zone; using the server's.");
        }
    }

    public DateOnly LocalDate(DateTime utc) => Dates.LocalDate(utc, Zone);

    public DateTime LocalTime(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc.ToUniversalTime(), DateTimeKind.Utc), Zone);
}
