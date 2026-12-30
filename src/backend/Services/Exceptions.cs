namespace NewTrending.Services;

/// <summary>
/// A crawl failed for a reason that can be shown to the user.
/// </summary>
public sealed class TrendingCrawlException(string message, Exception? innerException = null)
    : Exception(message, innerException);

/// <summary>
/// Another crawl is already running.
/// </summary>
public sealed class TrendingDownloadBusyException()
    : Exception("正在抓取中，请稍后重试");
