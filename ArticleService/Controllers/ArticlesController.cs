
using ArticleService.Models;
using ArticleService.Services;
using ArticleService.Sharding;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArticleService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ArticlesController : ControllerBase
    {
    private readonly IArticleDbContextFactory _factory;
    private readonly IArticleCache _cache;

    public ArticlesController(IArticleDbContextFactory factory, IArticleCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    private string ResolveRegion()
        {
            var r = HttpContext.Request.Query["region"].FirstOrDefault() ??
                    HttpContext.Request.Headers["X-Region"].FirstOrDefault();
            return Regions.Normalize(r);
        }


    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var region = ResolveRegion();

        var cached = await _cache.TryGetAsync(region, id);
        if (cached is not null) { Response.Headers["X-Cache-Article"] = "HIT"; return Ok(cached); }

        await using var db = _factory.Create(region);
        var article = await db.Articles.FindAsync(id);
        if (article == null) return NotFound();

        await _cache.SetAsync(region, article);
        Response.Headers["X-Cache-Article"] = "MISS";
        return Ok(article);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int take = 20)
    {

        var region = ResolveRegion();
        var cached = await _cache.TryGetRecentAsync(region, take);
        if (cached is not null) { Response.Headers["X-Cache-ArticleList"] = "HIT"; return Ok(cached); }

        await using var db = _factory.Create(region);
        var list = await db.Articles.OrderByDescending(a => a.PublishedAt ?? a.CreatedAt)
                                    .Take(Math.Clamp(take, 1, 100)).ToListAsync();
        await _cache.SetRecentAsync(region, list);
        Response.Headers["X-Cache-ArticleList"] = "MISS";
        return Ok(list);
    }


    [HttpPost]
        public async Task<IActionResult> Post([FromBody] Article article)
        {
            var region = ResolveRegion();
            await using var db = _factory.Create(region);
            article.Id = Guid.NewGuid();
            article.CreatedAt = DateTime.UtcNow;
            article.UpdatedAt = DateTime.UtcNow;
            db.Articles.Add(article);
            await db.SaveChangesAsync();
            return CreatedAtAction(nameof(Get), new { id = article.Id, region }, article);
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Put(Guid id, [FromBody] Article updated)
        {
            var region = ResolveRegion();
            await using var db = _factory.Create(region);
            var existing = await db.Articles.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Title = updated.Title;
            existing.Content = updated.Content;
            existing.Author = updated.Author;
            existing.PublishedAt = updated.PublishedAt;
            existing.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return NoContent();
        }


        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var region = ResolveRegion();
            await using var db = _factory.Create(region);
            var existing = await db.Articles.FindAsync(id);
            if (existing == null) return NotFound();
            db.Articles.Remove(existing);
            await db.SaveChangesAsync();
            return NoContent();
        }
    }
}

