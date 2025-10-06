using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProfanityService.Data;
using ProfanityService.Dtos;
using ProfanityService.Models;
using System.Text.RegularExpressions;

namespace ProfanityService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProfanityController : ControllerBase
{
    private readonly ProfanityDbContext _db;
    private static readonly Regex NonAlpha = new(@"[^\p{L}\p{N}\s]", RegexOptions.Compiled);

    public ProfanityController(ProfanityDbContext db) => _db = db;

 
    [HttpGet("check")]
    public async Task<ActionResult<CheckResponse>> Check([FromQuery] string text)
    {
        var clean = NonAlpha.Replace(text ?? string.Empty, " ").ToLowerInvariant();
        var words = await _db.Words.Where(w => w.IsActive).Select(w => w.WordText.ToLower()).ToListAsync();

        var hits = new List<Hit>();
        foreach (var w in words)
        {
            var idx = clean.IndexOf(w, StringComparison.Ordinal);
            if (idx >= 0) hits.Add(new Hit(w, idx));
        }

        return Ok(new CheckResponse(hits.Count == 0, hits));
    }


    [HttpGet("words")]
    public async Task<ActionResult<IEnumerable<Word>>> GetWords()
        => Ok(await _db.Words.OrderBy(w => w.WordText).ToListAsync());

 
    [HttpPost("words")]
    public async Task<IActionResult> AddWord([FromBody] Word input)
    {
        var word = new Word { WordText = input.WordText.Trim(), Severity = input.Severity, IsActive = true };
        _db.Words.Add(word);
        await _db.SaveChangesAsync();
        return Created($"/api/profanity/words/{word.Id}", word);
    }

    [HttpDelete("words/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var w = await _db.Words.FindAsync(id);
        if (w is null) return NotFound();
        _db.Words.Remove(w);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}