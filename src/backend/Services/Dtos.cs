namespace NewTrending.Services;

public sealed record ProxySettings(bool ProxyEnabled, string ProxyUrl);

public sealed record SaveSettingsRequest(bool ProxyEnabled, string? ProxyUrl);

public sealed record TrendingItem(
    long Id,
    string FullName,
    string? Description,
    string? Language,
    long Stars,
    long Forks,
    long StarsToday,
    string Url,
    DateTime CreatedAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record DownloadResult(int Fetched, int Inserted, int Skipped);

public sealed record ScrapedRepository(
    string FullName,
    string? Description,
    string? Language,
    long Stars,
    long Forks,
    long StarsToday);
