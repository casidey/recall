using Recall.Models;

namespace Recall.Services;

/// <summary>
/// Optional background job: every few hours, pulls new LeetCode solves into every linked user's inbox.
/// It needs the Supabase service-role key (Supabase:ServiceRoleKey) because it writes for many users.
/// Without the key it does nothing and users press "Sync now" instead.
/// </summary>
public sealed class LeetCodeSyncWorker(IConfiguration config, IServiceScopeFactory scopes, ILogger<LeetCodeSyncWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var url = config["Supabase:Url"];
        var serviceKey = config["Supabase:ServiceRoleKey"];
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(serviceKey))
        {
            log.LogInformation("Automatic LeetCode sync is off (no Supabase:ServiceRoleKey). \"Sync now\" still works.");
            return;
        }

        var hours = Math.Max(1, config.GetValue("LeetCode:SyncIntervalHours", 3));
        var db = new Supabase.Client(url, serviceKey, new Supabase.SupabaseOptions { AutoConnectRealtime = false, AutoRefreshToken = false });
        using var timer = new PeriodicTimer(TimeSpan.FromHours(hours));

        do
        {
            try
            {
                await SyncEveryoneAsync(db, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "LeetCode sync round failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SyncEveryoneAsync(Supabase.Client db, CancellationToken ct)
    {
        var profiles = (await db.From<Profile>().Get(ct)).Models;
        using var scope = scopes.CreateScope();
        var importer = scope.ServiceProvider.GetRequiredService<LeetCodeImporter>();

        foreach (var p in profiles.Where(p => !string.IsNullOrWhiteSpace(p.LeetCodeUsername)))
        {
            try
            {
                var added = await importer.SyncUserAsync(db, p.UserId, ct);
                if (added > 0) log.LogInformation("Imported {Count} LeetCode solves for {User}.", added, p.UserId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogInformation("LeetCode sync skipped a user: {Message}", ex.Message);
            }
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }
}
