using CommentService.Cache;
using CommentService.Data;
using CommentService.Dtos;               
using CommentService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using System.Net.Http.Json;


namespace CommentService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommentsController : ControllerBase
{
    private readonly CommentDbContext _db;
    private readonly IHttpClientFactory _http;
    private readonly ICommentCache _cache;

    public CommentsController(CommentDbContext db, IHttpClientFactory http, ICommentCache cache)
    {
        _db = db; 
         _http = http;
        _cache = cache;
    }

    [HttpPost]
    public async Task<IActionResult> Post([FromBody] CreateComment input)
    {
        var client = _http.CreateClient("Profanity");
        bool isClean = false;
        string? reason = null;

        try
        {
            var resp = await client.GetFromJsonAsync<CheckResponse>(
                $"api/profanity/check?text={Uri.EscapeDataString(input.Body)}");

            isClean = resp?.isClean ?? true;
            reason = (resp != null && !resp.isClean)
                ? $"profanity: {string.Join(',', resp.hits.Select(h => h.word))}"
                : null;
        }
        catch (BrokenCircuitException)
        {
            isClean = false;
            reason = "profanity-service-unavailable (circuit-open)";
        }
        catch
        {
            isClean = false;
            reason = "profanity-service-unavailable";
        }

        var entity = new Comment
        {
            Id = Guid.NewGuid(),
            ArticleId = input.ArticleId,
            Author = input.Author,
            Body = input.Body,
            IsFlagged = !isClean,
            ModerationReason = reason,
            CreatedAt = DateTime.UtcNow
        };

        _db.Comments.Add(entity);
        await _db.SaveChangesAsync();
        await _cache.InvalidateAsync(entity.ArticleId);
        return Created($"/api/comments/{entity.Id}", entity);
    }


    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] Guid articleId, [FromQuery] int take = 20)
    {
        take = Math.Clamp(take, 1, 100);

        var cached = await _cache.TryGetAsync(articleId, take);
        if (cached is not null) { Response.Headers["X-Cache-Comments"] = "HIT"; return Ok(cached); }

        var list = await _db.Comments.Where(c => c.ArticleId == articleId)
                                     .OrderByDescending(c => c.CreatedAt)
                                     .Take(take).ToListAsync();
        await _cache.SetAsync(articleId, list);
        Response.Headers["X-Cache-Comments"] = "MISS";
        return Ok(list);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var c = await _db.Comments.FindAsync(id);
        if (c is null) return NotFound();
        _db.Remove(c);
        await _db.SaveChangesAsync();
        await _cache.InvalidateAsync(c.ArticleId);
        return NoContent();
    }
}