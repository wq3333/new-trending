namespace NewTrending.Services;

/// <summary>
/// Serializes manual and scheduled crawls. Only one crawl runs at a time.
/// </summary>
public sealed class TrendingDownloadService(IServiceScopeFactory scopeFactory, ILogger<TrendingDownloadService> logger)
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<DownloadResult> DownloadAsync(CancellationToken ct)
    {
        if (!await _gate.WaitAsync(0, ct))
        {
            throw new TrendingDownloadBusyException();
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var crawler = scope.ServiceProvider.GetRequiredService<TrendingCrawler>();
            return await crawler.CrawlAsync(ct);
        }
        catch (TrendingCrawlException ex)
        {
            logger.LogError(ex, "GitHub Trending 抓取失败：{Message}", ex.Message);
            throw;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            logger.LogInformation("GitHub Trending 抓取已取消");
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "GitHub Trending 抓取出错");
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }
}
