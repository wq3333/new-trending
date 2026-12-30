namespace NewTrending.Services;

/// <summary>
/// Runs an immediate crawl on startup, then crawls once per hour.
/// </summary>
public sealed class TrendingBackgroundService(
    TrendingDownloadService downloadService,
    ILogger<TrendingBackgroundService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("定时抓取任务已启动：启动后立即抓取一次，之后每 {Hours} 小时抓取一次", Interval.TotalHours);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await downloadService.DownloadAsync(stoppingToken);
            }
            catch (TrendingDownloadBusyException)
            {
                logger.LogInformation("定时抓取跳过：当前已有抓取任务正在执行");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception)
            {
                // DownloadService 已记录失败原因，等待下一次调度。
            }

            try
            {
                await Task.Delay(Interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
