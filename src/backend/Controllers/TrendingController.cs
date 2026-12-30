using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using NewTrending.Services;

namespace NewTrending.Controllers;

[ApiController]
[Route("api/trending")]
public sealed class TrendingController(
    TrendingQueryService queryService,
    TrendingDownloadService downloadService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] string? name,
        [FromQuery] string? startDate,
        [FromQuery] string? endDate,
        [FromQuery] bool onlyToday = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!TryParseDate(startDate, out var start, out var error))
        {
            return BadRequest(new { message = error });
        }

        if (!TryParseDate(endDate, out var end, out error))
        {
            return BadRequest(new { message = error });
        }

        if (start is not null && end is not null && start.Value > end.Value)
        {
            return BadRequest(new { message = "开始日期不能晚于结束日期" });
        }

        var result = await queryService.QueryAsync(name, start, end, onlyToday, page, pageSize, ct);
        return Ok(result);
    }

    [HttpPost("download")]
    public async Task<IActionResult> Download(CancellationToken ct)
    {
        try
        {
            return Ok(await downloadService.DownloadAsync(ct));
        }
        catch (TrendingDownloadBusyException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (TrendingCrawlException ex)
        {
            return StatusCode(StatusCodes.Status502BadGateway, new { message = ex.Message });
        }
        catch (OperationCanceledException) when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            return StatusCode(499);
        }
    }

    private static bool TryParseDate(string? value, out DateOnly? date, out string? error)
    {
        date = null;
        error = null;

        if (string.IsNullOrWhiteSpace(value)) return true;

        if (DateOnly.TryParseExact(value.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            date = parsed;
            return true;
        }

        error = "日期格式无效，应为 yyyy-MM-dd";
        return false;
    }
}
