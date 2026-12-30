using Microsoft.AspNetCore.Mvc;
using NewTrending.Services;

namespace NewTrending.Controllers;

[ApiController]
[Route("api/settings")]
public sealed class SettingsController(SettingService settingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ProxySettings>> Get(CancellationToken ct)
    {
        return Ok(await settingService.GetProxySettingsAsync(ct));
    }

    [HttpPut]
    public async Task<ActionResult<ProxySettings>> Save([FromBody] SaveSettingsRequest request, CancellationToken ct)
    {
        var proxyUrl = request.ProxyUrl?.Trim() ?? string.Empty;
        if (!TryValidateProxyUrl(proxyUrl, out var error))
        {
            return BadRequest(new { message = error });
        }

        await settingService.SaveProxySettingsAsync(request.ProxyEnabled, proxyUrl, ct);
        return Ok(new ProxySettings(request.ProxyEnabled, proxyUrl));
    }

    private static bool TryValidateProxyUrl(string proxyUrl, out string error)
    {
        error = string.Empty;

        if (string.IsNullOrWhiteSpace(proxyUrl))
        {
            error = "代理服务器地址不能为空";
            return false;
        }

        if (!Uri.TryCreate(proxyUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrWhiteSpace(uri.Host))
        {
            error = "代理服务器地址必须是有效的 http 或 https 地址";
            return false;
        }

        return true;
    }
}
