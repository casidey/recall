using Microsoft.AspNetCore.HttpOverrides;
using Recall.Components;
using Recall.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Supabase: one client per browser tab (Blazor circuit), so each signed-in user has their own session.
// This is a Blazor Server app: the client runs on the server and keys never reach the browser.
var supabaseUrl = builder.Configuration["Supabase:Url"];
var supabaseKey = builder.Configuration["Supabase:Key"];
if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(supabaseKey) ||
    supabaseUrl.Contains("YOUR-REF") || supabaseKey.EndsWith("..."))
{
    throw new InvalidOperationException(
        "Supabase is not configured. In appsettings.json, set Supabase:Url to your Project URL " +
        "and Supabase:Key to your publishable (anon) key (Supabase dashboard -> Project Settings -> API Keys).");
}

builder.Services.AddScoped(_ => new Supabase.Client(supabaseUrl, supabaseKey,
    new Supabase.SupabaseOptions { AutoConnectRealtime = false, AutoRefreshToken = true }));
builder.Services.AddScoped<AuthSession>();
builder.Services.AddScoped<UserClock>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<RecallRepository>();
builder.Services.AddScoped<RecallState>();

// LeetCode: server-side calls to its public GraphQL endpoint, plus an optional background sync.
builder.Services.AddHttpClient<LeetCodeClient>(http =>
{
    http.Timeout = TimeSpan.FromSeconds(20);
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; RecallSpacedRepetition/1.0)");
});
builder.Services.AddTransient<LeetCodeImporter>();
builder.Services.AddHostedService<LeetCodeSyncWorker>();

// Hosts like Render end HTTPS at their proxy and forward plain HTTP. Trust the forwarded headers so the app
// knows the original request was HTTPS (otherwise the HTTPS redirect below would loop).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection(); // local development runs on plain http://localhost:5180
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
