using ArticleService.Models;
using System.Text.Json;
using Prometheus;
using StackExchange.Redis;


namespace ArticleService.Services
{


    public interface IArticleCache
    {
        Task<Article?> TryGetAsync(string region, Guid id);
        Task SetAsync(string region, Article article);
        Task<IReadOnlyList<Article>?> TryGetRecentAsync(string region, int take);
        Task SetRecentAsync(string region, IReadOnlyList<Article> items);
    }

    public class RedisArticleCache : IArticleCache
    {
        private readonly IDatabase _db;
        private readonly string _p;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
        private static readonly Counter Hits = Metrics.CreateCounter(
                    "article_cache_hits_total",
                    "Article cache hits",
                    new CounterConfiguration
                    {
                        LabelNames = new[] { "op", "region" }
                    });
        private static readonly Counter Misses = Metrics.CreateCounter(
                    "article_cache_misses_total",
                    "Article cache misses",
                    new CounterConfiguration
                    {
                        LabelNames = new[] { "op", "region" }
                    });

        private static readonly Counter ListHits = Metrics.CreateCounter(
            "article_list_cache_hits_total", "Article list cache hits");
        private static readonly Counter ListMisses = Metrics.CreateCounter(
            "article_list_cache_misses_total", "Article list cache misses");
        public RedisArticleCache(IConnectionMultiplexer mux, IConfiguration cfg)
        {
            _db = mux.GetDatabase();
            _p = (cfg.GetSection("Redis")["KeyPrefix"] ?? "hh") + ":articles";
        }

        static string AKey(string p, string region, Guid id) => $"{p}:item:{region}:{id}";
        static string LatestKey(string p, string region) => $"{p}:latest:{region}";

        public async Task<Article?> TryGetAsync(string region, Guid id)
        {
            var v = await _db.StringGetAsync(AKey(_p, region, id));
            if (v.HasValue) { Hits.WithLabels("get", region).Inc(); return JsonSerializer.Deserialize<Article>(v!); }
            Misses.WithLabels("get", region).Inc(); return null;
        }

        public Task SetAsync(string region, Article a)
        {
            //behold 15 days to cover "latest 14 days"
            return _db.StringSetAsync(AKey(_p, region, a.Id), JsonSerializer.Serialize(a, _json), TimeSpan.FromDays(15));
        }

        public async Task<IReadOnlyList<Article>?> TryGetRecentAsync(string region, int take)
        {
            var v = await _db.StringGetAsync(LatestKey(_p, region));
            if (!v.HasValue) { Misses.WithLabels("list", region).Inc(); return null; }
            Hits.WithLabels("list", region).Inc();
            var all = JsonSerializer.Deserialize<List<Article>>(v!, _json) ?? new();
            return all.Take(Math.Clamp(take, 1, 100)).ToList();
        }

        public Task SetRecentAsync(string region, IReadOnlyList<Article> items)
            => _db.StringSetAsync(LatestKey(_p, region), JsonSerializer.Serialize(items, _json), TimeSpan.FromMinutes(30));

    }
}
