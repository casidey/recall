using Recall.Models;
using Recall.Models.Enums;

namespace Recall.Domain;

/// <summary>
/// A sample library of real LeetCode problems with a simulated review history, so every screen has data to show.
/// Settings → "Load sample library" adds it to an empty account.
/// </summary>
public static class SampleLibrary
{
    private sealed record Row(int Number, string Title, string Slug, Difficulty Difficulty, string[] Structures, string[] Techniques, string[]? Hints = null, string? Notes = null);

    private static readonly Row[] Rows =
    {
        new(124, "Binary Tree Maximum Path Sum", "binary-tree-maximum-path-sum", Difficulty.Hard, new[] { "Tree" }, new[] { "DFS", "Recursion" },
            new[]
            {
                "Post-order DFS. Each call returns the max gain of one branch.",
                "The path through a node is left + val + right, but you can only return val + max(left, right) to the parent. Clamp negative gains to 0.",
                "gain(n): if !n return 0\n  l = max(gain(n.left), 0); r = max(gain(n.right), 0)\n  best = max(best, n.val + l + r)\n  return n.val + max(l, r)",
            },
            "Tripped on negatives last time: clamp each child gain at 0.\nStart the global best at -infinity, not 0 (a tree can be all negative).\nTime O(n), space O(h)."),
        new(76, "Minimum Window Substring", "minimum-window-substring", Difficulty.Hard, new[] { "String", "Hash table" }, new[] { "Sliding window" },
            new[]
            {
                "Variable-size sliding window with a character count map.",
                "Track how many required characters are fully satisfied (\"formed\"). Expand right until formed == required, then shrink left while it stays valid.",
                "need = count(t); have = {}; formed = 0\nfor r in s: add s[r]; if have[c] == need[c]: formed++\n  while formed == len(need): record window; remove s[l]; l++",
            },
            "Compare counts only when they become equal, not >=, or \"formed\" double-counts.\nReturn \"\" when no window exists."),
        new(300, "Longest Increasing Subsequence", "longest-increasing-subsequence", Difficulty.Medium, new[] { "Array" }, new[] { "Dynamic programming", "Binary search" },
            new[]
            {
                "O(n²) DP works; there is an O(n log n) version with a \"tails\" array.",
                "tails[k] = smallest possible tail of an increasing subsequence of length k+1. It stays sorted.",
                "for x in nums: i = lower_bound(tails, x); if i == len: append x else tails[i] = x\nanswer = len(tails)",
            },
            "tails is NOT the actual subsequence, only its length is right.\nUse lower_bound (strictly increasing)."),
        new(207, "Course Schedule", "course-schedule", Difficulty.Medium, new[] { "Graph" }, new[] { "Topological sort", "BFS" },
            new[]
            {
                "It is cycle detection in a directed graph.",
                "Kahn's algorithm: repeatedly take nodes with in-degree 0. If you can't take all of them, there's a cycle.",
                "build adj + indeg; queue all indeg 0\nwhile q: n = pop; seen++; for m in adj[n]: indeg[m]--; if 0: push m\nreturn seen == numCourses",
            },
            "Edge direction: [a, b] means b → a."),
        new(322, "Coin Change", "coin-change", Difficulty.Medium, new[] { "Array" }, new[] { "Dynamic programming" },
            new[]
            {
                "Unbounded knapsack: minimum coins for every amount up to the target.",
                "dp[a] = 1 + min(dp[a - c]) over coins c ≤ a. Initialise with a value bigger than any answer.",
                "dp = [0] + [inf]*amount\nfor a in 1..amount: for c in coins: if c <= a: dp[a] = min(dp[a], dp[a-c] + 1)\nreturn dp[amount] if < inf else -1",
            },
            "Greedy fails (coins [1,3,4], amount 6).\nUse amount + 1 as \"infinity\" to avoid overflow."),
        new(3, "Longest Substring Without Repeating Characters", "longest-substring-without-repeating-characters", Difficulty.Medium, new[] { "String", "Hash table" }, new[] { "Sliding window" },
            new[]
            {
                "Sliding window; the window must never contain a duplicate.",
                "Store the last index of each character and jump the left edge past it.",
                "for r, c in s: if c in last and last[c] >= l: l = last[c] + 1\n  last[c] = r; best = max(best, r - l + 1)",
            },
            "Check last[c] >= l, otherwise l can move backwards."),
        new(42, "Trapping Rain Water", "trapping-rain-water", Difficulty.Hard, new[] { "Array", "Stack" }, new[] { "Two pointers", "Monotonic stack" },
            new[]
            {
                "Water above a bar = min(max left, max right) - height.",
                "Two pointers: move the side with the smaller max, because that side decides the water level.",
                "l, r = 0, n-1; lmax = rmax = 0\nwhile l < r: if h[l] < h[r]: lmax = max(lmax, h[l]); water += lmax - h[l]; l++\n  else: mirror on the right",
            },
            "Prefix/suffix max arrays are the easier version to derive in an interview."),
        new(200, "Number of Islands", "number-of-islands", Difficulty.Medium, new[] { "Matrix", "Graph" }, new[] { "DFS", "BFS" },
            new[]
            {
                "Count connected components in a grid.",
                "Each time you find unvisited land, flood-fill it so it is never counted again.",
                "for each cell: if grid[r][c] == \"1\": count++; dfs(r, c) marking cells \"0\"",
            },
            "Iterative BFS avoids recursion depth limits on big grids."),
        new(72, "Edit Distance", "edit-distance", Difficulty.Hard, new[] { "String" }, new[] { "Dynamic programming" },
            new[]
            {
                "2D DP over prefixes of both words.",
                "dp[i][j] = dp[i-1][j-1] if chars match, else 1 + min(insert, delete, replace).",
                "dp[i][0] = i, dp[0][j] = j\ndp[i][j] = a[i-1]==b[j-1] ? dp[i-1][j-1] : 1 + min(dp[i-1][j], dp[i][j-1], dp[i-1][j-1])",
            },
            "Off-by-one: dp is (m+1) × (n+1)."),
        new(15, "3Sum", "3sum", Difficulty.Medium, new[] { "Array" }, new[] { "Two pointers", "Sorting" },
            new[]
            {
                "Sort first, then fix one number.",
                "For each i, run two pointers on the rest looking for -nums[i]. Skip duplicates at every level.",
                "sort; for i: if i > 0 and same as prev: continue\n  l, r = i+1, n-1; move by sum vs 0; on hit skip dup l and r",
            },
            "Duplicate skipping is where the bugs are."),
        new(239, "Sliding Window Maximum", "sliding-window-maximum", Difficulty.Hard, new[] { "Array", "Queue" }, new[] { "Sliding window", "Monotonic stack" },
            new[]
            {
                "Keep a deque of indices whose values are decreasing.",
                "Before pushing i, pop smaller values from the back; pop the front when it leaves the window.",
                "for i: pop back while nums[back] <= nums[i]; push i\n  if front <= i - k: pop front; if i >= k-1: out.append(nums[front])",
            },
            "Store indices, not values, so you can tell when the front expires."),
        new(424, "Longest Repeating Character Replacement", "longest-repeating-character-replacement", Difficulty.Medium, new[] { "String" }, new[] { "Sliding window" }),
        new(121, "Best Time to Buy and Sell Stock", "best-time-to-buy-and-sell-stock", Difficulty.Easy, new[] { "Array" }, new[] { "Sliding window", "Greedy" }),
        new(70, "Climbing Stairs", "climbing-stairs", Difficulty.Easy, Array.Empty<string>(), new[] { "Dynamic programming" }),
        new(198, "House Robber", "house-robber", Difficulty.Medium, new[] { "Array" }, new[] { "Dynamic programming" }),
        new(312, "Burst Balloons", "burst-balloons", Difficulty.Hard, new[] { "Array" }, new[] { "Dynamic programming" }),
        new(10, "Regular Expression Matching", "regular-expression-matching", Difficulty.Hard, new[] { "String" }, new[] { "Dynamic programming", "Recursion" }),
        new(104, "Maximum Depth of Binary Tree", "maximum-depth-of-binary-tree", Difficulty.Easy, new[] { "Tree" }, new[] { "DFS", "Recursion" }),
        new(236, "Lowest Common Ancestor of a Binary Tree", "lowest-common-ancestor-of-a-binary-tree", Difficulty.Medium, new[] { "Tree" }, new[] { "DFS", "Recursion" }),
        new(297, "Serialize and Deserialize Binary Tree", "serialize-and-deserialize-binary-tree", Difficulty.Hard, new[] { "Tree" }, new[] { "DFS", "BFS", "Design" }),
        new(98, "Validate Binary Search Tree", "validate-binary-search-tree", Difficulty.Medium, new[] { "Tree", "Binary search tree" }, new[] { "DFS" }),
        new(127, "Word Ladder", "word-ladder", Difficulty.Hard, new[] { "String", "Hash table", "Graph" }, new[] { "BFS" }),
        new(994, "Rotting Oranges", "rotting-oranges", Difficulty.Medium, new[] { "Matrix" }, new[] { "BFS" }),
        new(11, "Container With Most Water", "container-with-most-water", Difficulty.Medium, new[] { "Array" }, new[] { "Two pointers", "Greedy" }),
        new(125, "Valid Palindrome", "valid-palindrome", Difficulty.Easy, new[] { "String" }, new[] { "Two pointers" }),
        new(704, "Binary Search", "binary-search", Difficulty.Easy, new[] { "Array" }, new[] { "Binary search" }),
        new(33, "Search in Rotated Sorted Array", "search-in-rotated-sorted-array", Difficulty.Medium, new[] { "Array" }, new[] { "Binary search" }),
        new(4, "Median of Two Sorted Arrays", "median-of-two-sorted-arrays", Difficulty.Hard, new[] { "Array" }, new[] { "Binary search", "Divide and conquer" }),
        new(46, "Permutations", "permutations", Difficulty.Medium, new[] { "Array" }, new[] { "Backtracking" }),
        new(51, "N-Queens", "n-queens", Difficulty.Hard, new[] { "Array" }, new[] { "Backtracking" }),
        new(20, "Valid Parentheses", "valid-parentheses", Difficulty.Easy, new[] { "String", "Stack" }, Array.Empty<string>()),
        new(55, "Jump Game", "jump-game", Difficulty.Medium, new[] { "Array" }, new[] { "Greedy", "Dynamic programming" }),
    };

    /// <summary>Problems the sample dashboard shows as due: slug → (due offset from today, last rating, hints used, interval).</summary>
    private static readonly Dictionary<string, (int Offset, Rating Rating, int Hints, int Interval)> DueToday = new()
    {
        ["binary-tree-maximum-path-sum"] = (-2, Rating.Struggled, 2, 3),
        ["minimum-window-substring"] = (0, Rating.Forgot, 3, 1),
        ["longest-increasing-subsequence"] = (0, Rating.Struggled, 1, 3),
        ["course-schedule"] = (0, Rating.Solid, 1, 6),
        ["coin-change"] = (0, Rating.Solid, 0, 8),
        ["longest-substring-without-repeating-characters"] = (0, Rating.Easy, 0, 21),
    };

    /// <summary>Reviewed earlier today.</summary>
    private static readonly string[] DoneToday = { "maximum-depth-of-binary-tree", "valid-palindrome" };

    private static readonly Dictionary<Difficulty, int> BaseSeconds = new() { [Difficulty.Easy] = 9 * 60, [Difficulty.Medium] = 22 * 60, [Difficulty.Hard] = 38 * 60 };
    private static readonly Dictionary<Difficulty, double> BaseSkill = new() { [Difficulty.Easy] = 0.94, [Difficulty.Medium] = 0.84, [Difficulty.Hard] = 0.7 };

    private static double SkillFor(Difficulty d, IReadOnlyCollection<string> techniques)
    {
        var s = BaseSkill[d];
        if (techniques.Contains("Dynamic programming")) s -= d == Difficulty.Hard ? 0.38 : 0.2;
        if (techniques.Contains("Sliding window") && d == Difficulty.Hard) s -= 0.3;
        if (techniques.Contains("BFS") && d == Difficulty.Hard) s -= 0.18;
        if (techniques.Contains("Backtracking")) s -= 0.1;
        if (techniques.Contains("Two pointers")) s += 0.08;
        return Math.Clamp(s, 0.08, 0.97);
    }

    public sealed record Library(List<Problem> Problems, List<Review> Reviews, List<InboxItem> Inbox);

    /// <summary>Builds the sample library relative to <paramref name="today"/> in the user's time zone.</summary>
    public static Library Build(DateOnly today, TimeZoneInfo zone, Guid userId, int seed = 42)
    {
        var random = new Random(seed);
        DateTime At(DateOnly day, int hour, int minute)
            => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new TimeOnly(hour, minute)), zone);

        (Rating Rating, int Hints, int Seconds) Pick(double skill, int firstSolveSeconds)
        {
            var good = random.NextDouble() < skill;
            var rating = good ? (random.NextDouble() < 0.35 ? Rating.Easy : Rating.Solid) : (random.NextDouble() < 0.4 ? Rating.Forgot : Rating.Struggled);
            var hints = good ? (random.NextDouble() < 0.25 ? 1 : 0) : 1 + random.Next(3);
            var seconds = (int)Math.Round(firstSolveSeconds * (good ? 0.45 + random.NextDouble() * 0.5 : 0.9 + random.NextDouble() * 0.6));
            return (rating, hints, seconds);
        }

        Review NewReview(Guid problemId, DateTime atUtc, Rating clicked, Rating effective, int hints, int? seconds) => new()
        {
            UserId = userId, ProblemId = problemId, ReviewedAt = atUtc, RawRating = (int)clicked, RatingValue = (int)effective, HintsUsed = hints, Seconds = seconds,
        };

        var problems = new List<Problem>();
        var reviews = new List<Review>();

        for (var idx = 0; idx < Rows.Length; idx++)
        {
            var row = Rows[idx];
            var p = new Problem
            {
                UserId = userId, Number = row.Number, Title = row.Title, Slug = row.Slug, Url = LeetCodeSlug.Url(row.Slug),
                Difficulty = row.Difficulty, Structures = row.Structures.ToList(), Techniques = row.Techniques.ToList(),
                Notes = row.Notes ?? string.Empty, Hints = row.Hints?.ToList() ?? new List<string>(),
                Source = idx % 3 == 0 ? ProblemSource.Manual : ProblemSource.LeetCode,
            };
            var skill = SkillFor(row.Difficulty, row.Techniques);
            var firstSeconds = (int)Math.Round(BaseSeconds[row.Difficulty] * (0.8 + random.NextDouble() * 0.5));
            p.FirstSolveSeconds = firstSeconds;

            // First solve
            var day = today.AddDays(-(72 - idx * 2));
            p.CreatedAt = At(day, 19, 30 + idx % 25);
            var first = Pick(skill, firstSeconds);
            var result = Scheduler.Schedule(ScheduleState.New, new Attempt(first.Rating, 0, firstSeconds, null), day, random);
            var mine = new List<Review> { NewReview(p.Id, p.CreatedAt, first.Rating, result.Rating, 0, firstSeconds) };
            Scheduler.Apply(p, result, 0, p.CreatedAt);

            // A review on every due date before today
            var n = 1;
            while (p.DueOn < today)
            {
                day = p.DueOn;
                var a = Pick(skill, firstSeconds);
                result = Scheduler.Schedule(ScheduleState.Of(p), new Attempt(a.Rating, a.Hints, a.Seconds, firstSeconds), day, random);
                var at = At(day, 20, (idx + n) % 60);
                mine.Add(NewReview(p.Id, at, a.Rating, result.Rating, a.Hints, a.Seconds));
                Scheduler.Apply(p, result, a.Hints, at);
                n++;
            }

            if (DueToday.TryGetValue(row.Slug, out var craft))
            {
                // A recent history that matches what the dashboard shows.
                var due = today.AddDays(craft.Offset);
                var lastDay = due.AddDays(-craft.Interval);
                var firstSolve = mine[0];
                mine.RemoveAll(r => r != firstSolve && Dates.LocalDate(r.ReviewedAt, zone) >= lastDay);
                var at = At(lastDay, 21, idx);
                var seconds = (int)Math.Round(firstSeconds * (craft.Rating >= Rating.Solid ? 0.6 : 1.1));
                mine.Add(NewReview(p.Id, at, craft.Rating, craft.Rating, craft.Hints, seconds));
                p.Ease = craft.Rating >= Rating.Solid ? 2.5 : 2.2;
                p.IntervalDays = craft.Interval;
                p.Reps = craft.Rating == Rating.Forgot ? 0 : 3;
                if (craft.Rating == Rating.Forgot) p.Lapses++;
                p.DueOn = due;
                p.LastRating = (int)craft.Rating;
                p.LastHintsUsed = craft.Hints;
                p.LastReviewedAt = at;
            }
            else if (p.DueOn <= today)
            {
                p.DueOn = today.AddDays(Math.Max(1, Math.Min(p.IntervalDays, 1 + idx % 9)));
            }

            reviews.AddRange(mine);
            problems.Add(p);
        }

        // Two reviews already done today.
        for (var i = 0; i < DoneToday.Length; i++)
        {
            var p = problems.First(x => x.Slug == DoneToday[i]);
            var seconds = (int)Math.Round((p.FirstSolveSeconds ?? 600) * 0.5);
            var at = At(today, 8, 10 + i * 25);
            var r = Scheduler.Schedule(ScheduleState.Of(p), new Attempt(Rating.Easy, 0, seconds, p.FirstSolveSeconds), today, random);
            reviews.Add(NewReview(p.Id, at, Rating.Easy, r.Rating, 0, seconds));
            Scheduler.Apply(p, r, 0, at);
        }

        // Fill any gap in the last 12 days so the sample has a streak.
        var active = reviews.Select(r => Dates.LocalDate(r.ReviewedAt, zone)).ToHashSet();
        for (var i = 1; i <= 12; i++)
        {
            var d = today.AddDays(-i);
            if (active.Contains(d)) continue;
            var p = problems[random.Next(problems.Count)];
            var a = Pick(SkillFor(p.Difficulty, p.Techniques), p.FirstSolveSeconds ?? 900);
            var effective = a.Hints >= Scheduler.HintCapThreshold && a.Rating > Rating.Struggled ? Rating.Struggled : a.Rating;
            reviews.Add(NewReview(p.Id, At(d, 19, i), a.Rating, effective, a.Hints, a.Seconds));
        }

        var inbox = new List<InboxItem>
        {
            new() { UserId = userId, SubmissionId = "sample-739", Slug = "daily-temperatures", Title = "Daily Temperatures", Number = 739, Difficulty = Difficulty.Medium, LcTags = new() { "Array", "Stack", "Monotonic Stack" }, SolvedAt = DateTime.UtcNow.AddHours(-5) },
            new() { UserId = userId, SubmissionId = "sample-217", Slug = "contains-duplicate", Title = "Contains Duplicate", Number = 217, Difficulty = Difficulty.Easy, LcTags = new() { "Array", "Hash Table", "Sorting" }, SolvedAt = DateTime.UtcNow.AddHours(-26) },
        };

        return new Library(problems, reviews, inbox);
    }
}
