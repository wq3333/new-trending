using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace NewTrending.Services;

/// <summary>
/// Parses repository entries from the GitHub trending HTML page.
/// </summary>
public static class GitHubTrendingParser
{
    private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex StarsTodayRegex = new(@"([\d][\d,\.]*\s*[kKmM]?)\s+stars?\s+today", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex CountRegex = new(@"([\d][\d,\.]*)\s*([kKmM]?)", RegexOptions.Compiled);

    public static IReadOnlyList<ScrapedRepository> Parse(string html)
    {
        var document = new HtmlParser().ParseDocument(html);
        var results = new List<ScrapedRepository>();

        foreach (var article in document.QuerySelectorAll("article.Box-row"))
        {
            var href = article.QuerySelector("h2 a[href]")?.GetAttribute("href");
            if (!TryGetFullName(href, out var fullName)) continue;

            var description = NormalizeText(article.QuerySelector("p")?.TextContent);
            if (description is { Length: > 1000 }) description = description[..1000];
            var language = NormalizeText(article.QuerySelector("[itemprop='programmingLanguage']")?.TextContent);
            if (language is { Length: > 100 }) language = language[..100];

            var stars = ParseCount(article.QuerySelector("a[href$='/stargazers']")?.TextContent);
            var forks = ParseCount(article.QuerySelector("a[href$='/forks']")?.TextContent);
            var starsToday = ParseStarsToday(article);

            results.Add(new ScrapedRepository(fullName, description, language, stars, forks, starsToday));
        }

        return results;
    }

    private static bool TryGetFullName(string? href, out string fullName)
    {
        fullName = string.Empty;
        if (string.IsNullOrWhiteSpace(href)) return false;

        var path = href.Trim();
        if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
        {
            path = uri.AbsolutePath;
        }

        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2) return false;

        fullName = Uri.UnescapeDataString($"{parts[0]}/{parts[1]}");
        return fullName.Length > 0 && !fullName.Contains('?') && !fullName.Contains('#');
    }

    private static long ParseStarsToday(IElement article)
    {
        foreach (var span in article.QuerySelectorAll("span"))
        {
            var text = span.TextContent;
            if (text.Contains("stars today", StringComparison.OrdinalIgnoreCase)
                || text.Contains("star today", StringComparison.OrdinalIgnoreCase))
            {
                return ParseCount(text);
            }
        }

        var match = StarsTodayRegex.Match(article.TextContent);
        return match.Success ? ParseCount(match.Groups[1].Value) : 0;
    }

    /// <summary>
    /// Parses counts such as "14,017" or "2,086 stars today"; supports k/m suffixes as a fallback.
    /// </summary>
    public static long ParseCount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;

        var match = CountRegex.Match(text);
        if (!match.Success) return 0;

        var numberPart = match.Groups[1].Value.Replace(",", string.Empty).TrimEnd('.');
        if (numberPart.Length == 0) return 0;

        var multiplier = match.Groups[2].Value.ToLowerInvariant() switch
        {
            "k" => 1_000d,
            "m" => 1_000_000d,
            _ => 1d,
        };

        if (multiplier == 1d && long.TryParse(numberPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var whole))
        {
            return whole;
        }

        return double.TryParse(numberPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? (long)Math.Round(value * multiplier, MidpointRounding.AwayFromZero)
            : 0;
    }

    private static string? NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var normalized = WhitespaceRegex.Replace(text, " ").Trim();
        return normalized.Length == 0 ? null : normalized;
    }
}
