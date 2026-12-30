namespace NewTrending.Entities;

/// <summary>
/// A GitHub repository captured from the daily trending page.
/// </summary>
public class TrendingRepo
{
    public long Id { get; set; }

    /// <summary>
    /// "owner/repo" as shown on GitHub. Unique (case-insensitive).
    /// </summary>
    public string FullName { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Language { get; set; }

    public long Stars { get; set; }

    public long Forks { get; set; }

    /// <summary>
    /// Stars gained today, as reported by the trending page.
    /// </summary>
    public long StarsToday { get; set; }

    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// First time the repository was stored (UTC).
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
