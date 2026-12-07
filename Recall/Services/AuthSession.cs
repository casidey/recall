using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Supabase.Gotrue;
using Supabase.Gotrue.Exceptions;
using Supabase.Gotrue.Interfaces;
using static Supabase.Gotrue.Constants;

namespace Recall.Services;

/// <summary>
/// Sign-in for one browser tab (one Blazor circuit). Each tab gets its own Supabase client, so users never share a session.
/// </summary>
/// <remarks>
/// The tokens are kept in the browser's localStorage, encrypted by ASP.NET Data Protection (ProtectedLocalStorage),
/// so a page reload or a new tab stays signed in. Supabase refreshes the access token on its own; every refresh is saved again.
/// </remarks>
public sealed class AuthSession(Supabase.Client db, ProtectedLocalStorage storage, ILogger<AuthSession> log) : IDisposable
{
    private const string StorageKey = "recall.session";

    private sealed record StoredTokens(string AccessToken, string RefreshToken);

    private bool initialized;

    /// <summary>True once the saved session (if any) has been restored.</summary>
    public bool IsReady { get; private set; }

    public User? User => db.Auth.CurrentUser;

    public Guid? UserId => Guid.TryParse(db.Auth.CurrentUser?.Id, out var id) ? id : null;

    public string? Email => db.Auth.CurrentUser?.Email;

    public bool IsSignedIn => UserId is not null;

    /// <summary>Raised after sign-in, sign-out, or when the saved session has been checked.</summary>
    public event Action? Changed;

    public async Task InitializeAsync()
    {
        if (initialized) return;
        initialized = true;

        await db.InitializeAsync();
        db.Auth.AddStateChangedListener(OnAuthStateChanged);

        try
        {
            var stored = await storage.GetAsync<StoredTokens>(StorageKey);
            if (stored.Success && stored.Value is { } tokens)
                await db.Auth.SetSession(tokens.AccessToken, tokens.RefreshToken);
        }
        catch (Exception ex)
        {
            // An expired or revoked refresh token, or a key from another machine: start signed out.
            log.LogInformation(ex, "Saved session could not be restored.");
            await ForgetAsync();
        }

        IsReady = true;
        Changed?.Invoke();
    }

    /// <summary>Signs in with email and password. Returns an error message, or null on success.</summary>
    public async Task<string?> SignInAsync(string email, string password)
    {
        try
        {
            var session = await db.Auth.SignIn(email.Trim(), password);
            return session?.User is null ? "Sign-in failed. Please try again." : null;
        }
        catch (GotrueException ex)
        {
            return Friendly(ex);
        }
    }

    /// <summary>Creates an account. When the project requires email confirmation, there is no session yet and a message says so.</summary>
    public async Task<(bool SignedIn, string? Message)> SignUpAsync(string email, string password)
    {
        try
        {
            var result = await db.Auth.SignUpAsync(SignUpType.Email, email.Trim(), password);
            if (result.Session?.AccessToken is not null && db.Auth.CurrentUser is not null)
                return (true, null);
            return (false, $"Check {email.Trim()} for a confirmation link, then sign in.");
        }
        catch (GotrueException ex)
        {
            return (false, Friendly(ex));
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            await db.Auth.SignOut();
        }
        catch (Exception ex)
        {
            log.LogInformation(ex, "Sign-out request failed; clearing the local session anyway.");
        }
        await ForgetAsync();
        Changed?.Invoke();
    }

    private void OnAuthStateChanged(IGotrueClient<User, Session> sender, AuthState state)
    {
        if (state is AuthState.SignedIn or AuthState.TokenRefreshed && sender.CurrentSession is { AccessToken: { } access, RefreshToken: { } refresh })
            _ = SaveAsync(new StoredTokens(access, refresh));
        if (state is AuthState.SignedIn or AuthState.SignedOut)
            Changed?.Invoke();
    }

    private async Task SaveAsync(StoredTokens tokens)
    {
        try
        {
            await storage.SetAsync(StorageKey, tokens);
        }
        catch (Exception ex)
        {
            // The tab may already be closed when a background refresh finishes.
            log.LogDebug(ex, "Could not save the session.");
        }
    }

    private async Task ForgetAsync()
    {
        try
        {
            await storage.DeleteAsync(StorageKey);
        }
        catch (Exception ex)
        {
            log.LogDebug(ex, "Could not clear the saved session.");
        }
    }

    private static string Friendly(GotrueException ex) => ex.Reason switch
    {
        FailureHint.Reason.UserBadMultiple or FailureHint.Reason.UserBadLogin or FailureHint.Reason.UserBadPassword
            => "Wrong email or password.",
        FailureHint.Reason.UserEmailNotConfirmed => "Confirm your email first: open the link Supabase sent you.",
        FailureHint.Reason.UserAlreadyRegistered => "That email already has an account. Sign in instead.",
        FailureHint.Reason.UserBadEmailAddress => "That email address doesn't look right.",
        FailureHint.Reason.UserTooManyRequests => "Too many attempts. Wait a minute and try again.",
        FailureHint.Reason.Offline or FailureHint.Reason.NetworkError => "Couldn't reach Supabase. Check your connection.",
        _ => "Sign-in failed: " + ex.Message,
    };

    public void Dispose()
    {
        db.Auth.RemoveStateChangedListener(OnAuthStateChanged);
        db.Auth.Shutdown(); // stops this tab's token-refresh timer
    }
}
