using Microsoft.EntityFrameworkCore;
using NewTrending.Data;
using NewTrending.Entities;

namespace NewTrending.Services;

public sealed class SettingService(AppDbContext db)
{
    public const string DefaultProxyUrl = "http://localhost:7890";

    private const string ProxyEnabledKey = "ProxyEnabled";
    private const string ProxyUrlKey = "ProxyUrl";

    public async Task<ProxySettings> GetProxySettingsAsync(CancellationToken ct = default)
    {
        var values = await db.Settings.AsNoTracking()
            .Where(x => x.Key == ProxyEnabledKey || x.Key == ProxyUrlKey)
            .ToDictionaryAsync(x => x.Key, x => x.Value, ct);

        var enabled = values.TryGetValue(ProxyEnabledKey, out var enabledValue)
            && bool.TryParse(enabledValue, out var parsed)
            && parsed;
        var url = values.TryGetValue(ProxyUrlKey, out var storedUrl) && !string.IsNullOrWhiteSpace(storedUrl)
            ? storedUrl
            : DefaultProxyUrl;

        return new ProxySettings(enabled, url);
    }

    public async Task SaveProxySettingsAsync(bool enabled, string proxyUrl, CancellationToken ct = default)
    {
        var existing = await db.Settings
            .Where(x => x.Key == ProxyEnabledKey || x.Key == ProxyUrlKey)
            .ToDictionaryAsync(x => x.Key, x => x, ct);

        Upsert(ProxyEnabledKey, enabled ? "true" : "false");
        Upsert(ProxyUrlKey, proxyUrl);
        await db.SaveChangesAsync(ct);

        void Upsert(string key, string value)
        {
            if (existing.TryGetValue(key, out var setting))
            {
                setting.Value = value;
            }
            else
            {
                db.Settings.Add(new Setting { Key = key, Value = value });
            }
        }
    }
}
