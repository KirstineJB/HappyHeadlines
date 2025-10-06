using ArticleService.Data;
using ArticleService.Models;
using ArticleService.Services;
using ArticleService.Sharding;
using Microsoft.EntityFrameworkCore;

public class ArticleCacheWarmupService : BackgroundService
{
    private readonly ILogger<ArticleCacheWarmupService> _log;
    private readonly IArticleDbContextFactory _factory;
    private readonly IArticleCache _cache;

    public ArticleCacheWarmupService(ILogger<ArticleCacheWarmupService> log,
                                     IArticleDbContextFactory factory,
                                     IArticleCache cache)
    { _log = log; _factory = factory; _cache = cache; }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        // kører med det samme, bagefter hver 10 minut
        while (!stop.IsCancellationRequested)
        {
            try
            {
                foreach (var region in Regions.Allowed)
                {
                    await using var db = _factory.Create(region);
                    var since = DateTime.UtcNow.AddDays(-14);
                    var query = db.Articles
                        .Where(a => (a.PublishedAt ?? a.CreatedAt) >= since)
                        .OrderByDescending(a => a.PublishedAt ?? a.CreatedAt);

                    var list = await query.Take(200).ToListAsync(stop);

                    // store individual items + a prebuilt "latest" list
                    foreach (var a in list) await _cache.SetAsync(region, a);
                    await _cache.SetRecentAsync(region, list);
                    _log.LogInformation("Prefilled article cache for {Region}: {Count} items", region, list.Count);
                }
            }
            catch (Exception ex) { _log.LogError(ex, "Article cache warmup failed"); }

            try { await Task.Delay(TimeSpan.FromMinutes(10), stop); } catch { }
        }
    }
}