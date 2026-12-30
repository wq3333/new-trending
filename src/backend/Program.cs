using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Net.Http.Headers;
using NewTrending;
using NewTrending.Data;
using NewTrending.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppPaths.RootDirectory,
});

builder.Configuration
    .SetBasePath(AppPaths.RootDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: true);

// appsettings.json 中第一个 WriteTo 是文件 Sink，这里把日志固定写到程序目录下的 data/logs。
builder.Configuration["Serilog:WriteTo:0:Args:path"] = AppPaths.LogsPath;

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services));
builder.Host.UseWindowsService(options => options.ServiceName = "NewTrending");

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={AppPaths.DatabasePath}"));
builder.Services.AddScoped<SettingService>();
builder.Services.AddScoped<TrendingQueryService>();
builder.Services.AddScoped<TrendingCrawler>();
builder.Services.AddSingleton<TrendingDownloadService>();
builder.Services.AddHostedService<TrendingBackgroundService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
    {
        // 客户端主动断开，无需记录错误。
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "未处理的请求异常：{Method} {Path}", context.Request.Method, context.Request.Path);
        if (!context.Response.HasStarted)
        {
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { message = "服务器内部错误，请稍后重试" });
        }
    }
});

var webRootPath = Path.Combine(AppPaths.RootDirectory, "wwwroot");
Directory.CreateDirectory(webRootPath);
var webRoot = new PhysicalFileProvider(webRootPath);
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = webRoot });
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = webRoot,
    OnPrepareResponse = ctx =>
    {
        // 静态资源统一使用协商缓存：no-cache 仍会通过 ETag / Last-Modified 返回 304，发布新版本后能及时拿到新文件。
        ctx.Context.Response.GetTypedHeaders().CacheControl = new CacheControlHeaderValue { NoCache = true };
    },
});

app.MapControllers();

Log.Information("NewTrending 已启动，数据目录：{DataDirectory}", AppPaths.DataDirectory);
app.Run();
