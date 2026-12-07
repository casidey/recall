# Recall

A spaced-repetition tracker for data structures & algorithms problems, built with **C# / .NET 8 Blazor** and **Supabase**.

- **Log solved problems** with difficulty, time taken, technique and structure tags, notes, and up to three hints you write yourself.
- **Rate your confidence** after every solve. A modified SM-2 schedules the next review and builds a daily **Due Today** dashboard.
- **Hint-first recall mode** hides your notes, makes you write your approach first, then reveals your hints one at a time. Opening 2+ hints caps the rating at *Struggled*.
- **Weak-spot heatmap** shows retention by technique (or structure) × difficulty, with one-click drills for the weakest cells.
- **LeetCode import**: paste a problem URL to fill in its details, or link your username so new accepted submissions land in an inbox.
- **Accounts**: email + password sign-in (Supabase Auth). Each user only sees their own data (row-level security).

## Tech stack

| Part | Choice |
|---|---|
| App | ASP.NET Core 8 Blazor Web App, Interactive Server render mode |
| Database & sign-in | Supabase (Postgres + Auth) through the `Supabase` C# client 8.12.0 |
| Styling | Tailwind CSS (CDN), Inter, Material Symbols icons |
| LeetCode | Server-side `HttpClient` calls to LeetCode's public GraphQL endpoint, plus an optional background sync (`BackgroundService`) |
| Tests | xUnit (`Recall.Tests`) |

## 1. Set up Supabase

1. Create a project at https://supabase.com.
2. **SQL Editor → New query →** paste all of `database/schema.sql` → **Run**. It creates the tables, row-level security and a trigger that makes a profile for each new account. It's safe to run again.
3. **Authentication → Sign In / Providers → Email** is on by default. For quick local testing you can turn off **Confirm email**; otherwise new users click a link in their inbox before signing in.
4. Copy your **Project URL** and **publishable (anon) key** from **Project Settings → API Keys**.

## 2. Configure and run

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download) (or newer).

Keep keys out of git with user secrets:

```bash
cd Recall
dotnet user-secrets set "Supabase:Url" "https://YOUR-REF.supabase.co"
dotnet user-secrets set "Supabase:Key" "sb_publishable_..."
dotnet run
```

(You can also put them in `Recall/appsettings.json`, the way KalsadaWatch does, but then don't commit that file with real keys.)

Open http://localhost:5180, create an account, and either log your first problem or go to **Settings → Load sample library** to try every screen with 32 real LeetCode problems and a made-up review history.

```bash
dotnet test          # from the repository root: scheduler, queue, heatmap, LeetCode parsing
```

### Optional: automatic LeetCode sync

"Sync now" in the Inbox always works. To also sync every linked user every 3 hours, give the app the **service-role key** (Project Settings → API Keys). It bypasses row-level security, so only ever keep it on the server and never commit it:

```bash
dotnet user-secrets set "Supabase:ServiceRoleKey" "sb_secret_..."
```

Change the interval with `LeetCode:SyncIntervalHours` in `appsettings.json`.

## Deploy (Render, free)

Blazor Server needs a host that runs .NET and keeps WebSocket connections open. Render's free plan does both and deploys from GitHub using the included `Dockerfile`.

1. Push this repository to GitHub.
2. On https://render.com: **New → Web Service →** connect the GitHub repo. Render detects the `Dockerfile` (Language: Docker). Instance type: **Free**.
3. Under **Environment Variables**, add:
   - `Supabase__Url` = your Project URL
   - `Supabase__Key` = your publishable key
4. **Deploy.** The first build takes a few minutes. Your link is `https://<name>.onrender.com`.
5. In Supabase → **Authentication → URL Configuration**, set **Site URL** to that link.

Free Render services sleep after 15 minutes without visitors, so the first visit after that takes about a minute to wake up.

## About the LeetCode integration

Recall uses LeetCode's public GraphQL endpoint (`leetcode.com/graphql`), called from the server. It is **unofficial**, so:

- It can change or rate-limit without notice. Every failure falls back to manual entry, and the rest of the app keeps working.
- Without signing in to LeetCode you only get the **latest 20 accepted submissions**. If you solve more than 20 between syncs, the oldest are missed; press **Sync now** after a big session.
- Recall never asks for your LeetCode password or session cookie.
- Problem statements are not stored, only the title, number, difficulty and tags. Details are cached in the shared `lc_problems` table, so each problem is fetched once.
- On a user's very first sync, recent solves of problems already in their library are skipped (so old solves don't count as reviews). After that, re-solving a tracked problem shows up in the inbox and rating it logs a review.

## How scheduling works

| Rating | Effect |
|---|---|
| 1 · Forgot | back to 1 day, counts as a lapse, ease −0.2 |
| 2 · Struggled | interval ×1.2, ease −0.15 |
| 3 · Solid | interval × ease (ease starts at 2.5) |
| 4 · Easy | interval × ease × 1.3, ease +0.15 |

- First solve: 1 / 2 / 3 / 6 days.
- **Hint cap:** opening 2 or more hints caps the rating at Struggled.
- **Time check:** taking over 1.5× your first-solve time lowers Solid/Easy by one step.
- **Spread:** intervals of 3+ days move by up to ±5%, so problems logged together don't come due together.
- **Daily cap** (Settings, default 10): extra due reviews wait for the next day, most overdue and weakest first.
- Due dates use the time zone of your browser.

The rules live in `Recall/Domain/Scheduler.cs` and `Recall/Domain/ReviewQueue.cs`, with tests in `Recall.Tests`.

## Project layout

```
Recall.sln
database/schema.sql          tables, row-level security, new-user trigger (run in the Supabase SQL editor)
Recall/
  Program.cs                 services: one Supabase client per browser tab, LeetCode HttpClient, background sync
  Models/                    Supabase table models (Problem, Review, InboxItem, Profile, LeetCodeProblem) and enums
  Domain/                    plain C#: scheduler, review queue, stats, weak spots, tag mapping, sample library
  Services/                  AuthSession, RecallRepository (queries), RecallState (app state + actions),
                             LeetCodeClient, LeetCodeImporter, LeetCodeSyncWorker, Display helpers
  Components/
    Layout/                  sidebar, mobile menu, search bar (⌘K), account menu, toasts
    Pages/                   Dashboard, RecallSession, Library, ProblemForm (log/edit), WeakSpotsPage, Inbox, Settings
    Shared/                  RecallCard, HeatmapGrid, QueueRow, InboxRow, TagInput, badges
    Account/SignIn.razor
  wwwroot/                   app.css, js/recall.js (time zone, keyboard shortcuts, backup download)
Recall.Tests/                xUnit tests
```

## How sign-in works

Each browser tab is a Blazor circuit with its own `Supabase.Client`, so sessions are never shared between users. After sign-in, the tokens are stored in the browser with `ProtectedLocalStorage` (encrypted by ASP.NET Data Protection), so a reload or a new tab stays signed in. Supabase refreshes the access token automatically, and each refresh is saved again.

## Keyboard shortcuts

- `⌘K` / `Ctrl+K`: search, or paste a LeetCode URL to import it
- In recall mode: `H` reveals the next hint, `1`–`4` rate, `Enter` goes to the next problem
