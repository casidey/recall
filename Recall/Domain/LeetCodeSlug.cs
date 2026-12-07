using System.Globalization;
using System.Text.RegularExpressions;

namespace Recall.Domain;

/// <summary>Helpers for LeetCode problem URLs and slugs (e.g. "coin-change").</summary>
public static partial class LeetCodeSlug
{
    [GeneratedRegex(@"leetcode\.(?:com|cn)/problems/([a-z0-9-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex UrlPattern();

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)+$", RegexOptions.IgnoreCase)]
    private static partial Regex SlugPattern();

    /// <summary>Pulls the slug out of a LeetCode URL, or accepts a bare slug. Null when it is neither.</summary>
    public static string? Parse(string? input)
    {
        var s = (input ?? string.Empty).Trim();
        var m = UrlPattern().Match(s);
        if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
        return SlugPattern().IsMatch(s) ? s.ToLowerInvariant() : null;
    }

    /// <summary>True when the text is a LeetCode problem link (used by the search bar to switch to import).</summary>
    public static bool LooksLikeUrl(string? input) => input is not null && UrlPattern().IsMatch(input);

    /// <summary>A valid slug: lowercase letters, digits and single dashes.</summary>
    public static bool IsValid(string? slug) => slug is not null && Regex.IsMatch(slug, @"^[a-z0-9]+(?:-[a-z0-9]+)*$");

    public static string Url(string slug) => $"https://leetcode.com/problems/{slug}/";

    private static readonly HashSet<string> SmallWords = new() { "a", "an", "and", "of", "in", "on", "the", "to", "with", "without", "or", "by", "for" };

    /// <summary>Best-effort title from a slug, used when LeetCode can't be reached.</summary>
    public static string TitleFromSlug(string slug)
        => string.Join(' ', slug.Split('-').Select((w, i) =>
        {
            if (w is "ii" or "iii" or "iv") return w.ToUpperInvariant();
            if (i > 0 && SmallWords.Contains(w)) return w;
            return w.Length == 0 ? w : char.ToUpper(w[0], CultureInfo.InvariantCulture) + w[1..];
        }));
}
