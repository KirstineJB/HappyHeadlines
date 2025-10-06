using CommentService.Models;
using StackExchange.Redis;
using Prometheus;
using System.Text.Json;

namespace CommentService.Cache
{
    public interface ICommentCache
    {
        Task<IReadOnlyList<Comment>?> TryGetAsync(Guid articleId, int take);
        Task SetAsync(Guid articleId, IReadOnlyList<Comment> comments);
        Task InvalidateAsync(Guid articleId);
        Task TouchAsync(Guid articleId); 
    }


    public class RedisCommentCache : ICommentCache
    {
        private readonly IDatabase _db;
        private readonly string _p;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

        // Metrics
        private static readonly Counter Hits = Metrics.CreateCounter(
            "comment_cache_hits_total", "Comment cache hits");
        private static readonly Counter Misses = Metrics.CreateCounter(
            "comment_cache_misses_total", "Comment cache misses");

        public RedisCommentCache(IConnectionMultiplexer mux, IConfiguration cfg)
        {
            _db = mux.GetDatabase();
            _p = (cfg.GetSection("Redis")["KeyPrefix"] ?? "hh") + ":comments";
        }

        string ListKey(Guid articleId) => $"{_p}:by-article:{articleId}";
        string LruKey() => $"{_p}:lru";

        public async Task<IReadOnlyList<Comment>?> TryGetAsync(Guid articleId, int take)
        {
            var v = await _db.StringGetAsync(ListKey(articleId));
            if (!v.HasValue) { Misses.Inc(); return null; }
            Hits.Inc();
            var all = JsonSerializer.Deserialize<List<Comment>>(v!, _json) ?? new();
            return all.Take(Math.Clamp(take, 1, 100)).ToList();
        }

        public async Task SetAsync(Guid articleId, IReadOnlyList<Comment> comments)
        {

            await _db.StringSetAsync(ListKey(articleId), JsonSerializer.Serialize(comments, _json));
            await TouchAsync(articleId);
        }

        public async Task InvalidateAsync(Guid articleId)
            => await _db.KeyDeleteAsync(ListKey(articleId));

        public async Task TouchAsync(Guid articleId)
        {
          
            var z = LruKey();
            var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            await _db.SortedSetAddAsync(z, articleId.ToString(), now);

            var count = await _db.SortedSetLengthAsync(z);
            if (count > 30)
            {
                var toRemove = await _db.SortedSetRangeByRankAsync(z, 0, (long)count - 31);
                if (toRemove.Length > 0)
                {
                    foreach (var id in toRemove)
                        await _db.KeyDeleteAsync(ListKey(Guid.Parse(id!)));
                    await _db.SortedSetRemoveRangeByRankAsync(z, 0, toRemove.Length - 1);
                }
            }
        }
    }
}
