using Microsoft.EntityFrameworkCore;
using NewTrending.Data;
using NewTrending.Entities;

namespace NewTrending.Services;

public sealed class TrendingQueryService(AppDbContext db)
{
    public async Task<PagedResult<TrendingItem>> QueryAsync(
        string? name,
        DateOnly? startDate,
        DateOnly? endDate,
        bool onlyToday,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        IQueryable<TrendingRepo> query = db.TrendingRepos.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var term = name.Trim().ToLowerInvariant();
            query = query.Where(x => x.FullName.ToLower().Contains(term));
        }

        if (onlyToday)
        {
            var (todayStartUtc, todayEndUtc) = GetLocalDayRangeUtc(DateOnly.FromDateTime(DateTime.Now));
            query = query.Where(x => x.CreatedAt >= todayStartUtc && x.CreatedAt < todayEndUtc);
        }

        if (startDate is { } start)
        {
            var startUtc = GetLocalDayRangeUtc(start).StartUtc;
            query = query.Where(x => x.CreatedAt >= startUtc);
        }

        if (endDate is { } end)
        {
            var endUtc = GetLocalDayRangeUtc(end).EndUtc;
            query = query.Where(x => x.CreatedAt < endUtc);
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows
            .Select(x => new TrendingItem(
                x.Id,
                x.FullName,
                x.Description,
                x.Language,
                x.Stars,
                x.Forks,
                x.StarsToday,
                x.Url,
                DateTime.SpecifyKind(x.CreatedAt, DateTimeKind.Utc)))
            .ToList();

        return new PagedResult<TrendingItem>(items, total, page, pageSize);
    }

    /// <summary>
    /// Converts a server-local calendar day into the UTC range [StartUtc, EndUtc).
    /// </summary>
    private static (DateTime StartUtc, DateTime EndUtc) GetLocalDayRangeUtc(DateOnly date)
    {
        var startLocal = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
        var endLocal = DateTime.SpecifyKind(date.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
        return (startLocal.ToUniversalTime(), endLocal.ToUniversalTime());
    }
}
