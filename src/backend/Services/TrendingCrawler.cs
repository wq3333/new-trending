using System.Diagnostics;
using System.Net;
using Microsoft.EntityFrameworkCore;
using NewTrending.Data;
using NewTrending.Entities;

namespace NewTrending.Services;

/// <summary>
/// Fetches the GitHub daily trending page and inserts repositories that are not stored yet.
/// Existing repositories are always skipped.
/// </summary>
public sealed class TrendingCrawler(AppDbContext db, SettingService settingService, ILogger<TrendingCrawler> logger)
{
    public const string TrendingUrl = "https://github.com/trending?since=daily";

    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    public async Task<DownloadResult> CrawlAsync(CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var proxy = await settingService.GetProxySettingsAsync(ct);
        logger.LogInformation("开始抓取 GitHub Trending（代理：{ProxyState}）", proxy.ProxyEnabled ? "已启用" : "未启用");

        var html = await FetchHtmlAsync(proxy, ct);

        IReadOnlyList<ScrapedRepository> scraped;
        try
        {
            scraped = GitHubTrendingParser.Parse(html);
        }
        catch (Exception ex)
        {
            throw new TrendingCrawlException("GitHub 页面解析失败，页面结构可能已变化", ex);
        }

        if (scraped.Count == 0)
        {
            throw new TrendingCrawlException("未能从 GitHub 页面解析到仓库，页面结构可能已变化");
        }

        var existingNames = await db.TrendingRepos.AsNoTracking().Select(x => x.FullName).ToListAsync(ct);
        var seen = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;
        var newRepos = new List<TrendingRepo>();

        foreach (var item in scraped)
        {
            if (!seen.Add(item.FullName)) continue;

            newRepos.Add(new TrendingRepo
            {
                FullName = item.FullName,
                Description = item.Description,
                Language = item.Language,
                Stars = item.Stars,
                Forks = item.Forks,
                StarsToday = item.StarsToday,
                Url = $"https://github.com/{item.FullName}",
                CreatedAt = now,
            });
        }

        if (newRepos.Count > 0)
        {
            db.TrendingRepos.AddRange(newRepos);
            await db.SaveChangesAsync(ct);
        }

        var skipped = scraped.Count - newRepos.Count;
        stopwatch.Stop();
        logger.LogInformation(
            "抓取完成：获取 {Fetched} 个，新增 {Inserted} 个，跳过 {Skipped} 个，耗时 {ElapsedMs} ms",
            scraped.Count, newRepos.Count, skipped, stopwatch.ElapsedMilliseconds);

        return new DownloadResult(scraped.Count, newRepos.Count, skipped);
    }

    private static async Task<string> FetchHtmlAsync(ProxySettings proxy, CancellationToken ct)
    {
        using var handler = new HttpClientHandler { UseProxy = proxy.ProxyEnabled };

        if (proxy.ProxyEnabled)
        {
            if (!Uri.TryCreate(proxy.ProxyUrl, UriKind.Absolute, out var proxyUri)
                || (proxyUri.Scheme != Uri.UriSchemeHttp && proxyUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new TrendingCrawlException("代理服务器地址无效，请到系统配置中修改");
            }

            handler.Proxy = new WebProxy(proxyUri);
        }

        using var client = new HttpClient(handler) { Timeout = RequestTimeout };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36 NewTrending/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml");
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

        try
        {
            using var response = await client.GetAsync(TrendingUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new TrendingCrawlException($"GitHub 返回异常状态码：{(int)response.StatusCode}");
            }

            return await response.Content.ReadAsStringAsync(ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new TrendingCrawlException("请求 GitHub 超时，请检查网络或代理设置");
        }
        catch (HttpRequestException ex)
        {
            throw new TrendingCrawlException(
                proxy.ProxyEnabled
                    ? "无法通过代理访问 GitHub，请检查代理地址和网络"
                    : "无法访问 GitHub，请检查网络或在系统配置中启用代理",
                ex);
        }
    }
}
