

namespace DraftService.Controllers;
using DraftService.Data;
using DraftService.Models;
using Microsoft.AspNetCore.Mvc;
    using Microsoft.EntityFrameworkCore;
    using System.Diagnostics;


    [ApiController]
    [Route("api/[controller]")]
    public class DraftsController : ControllerBase
    {
        private readonly DraftDbContext _db;
        private readonly ILogger<DraftsController> _log;

        public DraftsController(DraftDbContext db, ILogger<DraftsController> log)
        {
            _db = db;
            _log = log;
        }

        private static string Preview(string? s, int max = 120)
            => string.IsNullOrEmpty(s) ? "" : (s.Length <= max ? s : s[..max] + "…");


        private IDisposable BeginRequestScope(object? extra = null)
        {
            var scope = new Dictionary<string, object?>
            {
                ["CorrelationId"] = HttpContext.Response.Headers["X-Correlation-Id"].ToString(),
                ["Route"] = HttpContext.Request.Path.Value,
                ["ClientIp"] = HttpContext.Connection.RemoteIpAddress?.ToString()
            };

            if (extra is not null)
            {
                foreach (var prop in extra.GetType().GetProperties())
                    scope[prop.Name] = prop.GetValue(extra);
            }

            return _log.BeginScope(scope!);
        }

        [HttpGet]
        public async Task<IActionResult> List([FromQuery] int take = 20)
        {
            using var _ = BeginRequestScope(new { take });

            if (take <= 0 || take > 100)
            {
                _log.LogWarning("Invalid 'take' value {Take}. Clamping to [1..100].", take);
                take = Math.Clamp(take, 1, 100);
            }

            var sw = Stopwatch.StartNew();
            try
            {
                _log.LogDebug("Fetching latest drafts from database.");
                var items = await _db.Drafts
                    .OrderByDescending(d => d.UpdatedAt)
                    .Take(take)
                    .ToListAsync();

                sw.Stop();
                _log.LogInformation("Fetched {Count} draft(s) in {ElapsedMs} ms.", items.Count, sw.ElapsedMilliseconds);
                return Ok(items);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Failed to list drafts after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                return Problem(statusCode: 500, title: "Failed to list drafts.");
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> Get(Guid id)
        {
            using var _ = BeginRequestScope(new { DraftId = id });

            var sw = Stopwatch.StartNew();
            try
            {
                _log.LogDebug("Loading draft {DraftId}.", id);
                var d = await _db.Drafts.FindAsync(id);
                sw.Stop();

                if (d is null)
                {
                    _log.LogWarning("Draft {DraftId} not found. Lookup took {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                    return NotFound(new ProblemDetails
                    {
                        Title = "Draft not found",
                        Status = StatusCodes.Status404NotFound,
                        Detail = $"No draft with id {id}."
                    });
                }

                _log.LogInformation("Draft {DraftId} loaded in {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Ok(d);
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Failed to load draft {DraftId} after {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Problem(statusCode: 500, title: "Failed to load draft.");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] Draft d)
        {
            using var _ = BeginRequestScope();

            if (!ModelState.IsValid)
            {
                _log.LogWarning("Create draft rejected: invalid model. Errors: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
                return ValidationProblem(ModelState);
            }

            d.Id = Guid.NewGuid();
            d.CreatedAt = d.UpdatedAt = DateTime.UtcNow;

       
            _log.LogDebug("Creating draft. Title={Title}, Author={Author}, Preview={Preview}",
                          d.Title, d.Author, Preview(d.Content));

            var sw = Stopwatch.StartNew();
            try
            {
                _db.Add(d);
                await _db.SaveChangesAsync();
                sw.Stop();

                using var _scope = BeginRequestScope(new { DraftId = d.Id });
                _log.LogInformation("Draft {DraftId} created by {Author} in {ElapsedMs} ms.",
                    d.Id, d.Author ?? "(unknown)", sw.ElapsedMilliseconds);

                return Created($"/api/drafts/{d.Id}", d);
            }
            catch (DbUpdateException ex)
            {
                sw.Stop();
                _log.LogError(ex, "Database error while creating draft after {ElapsedMs} ms.", sw.ElapsedMilliseconds);
                return Problem(statusCode: 500, title: "Database error while creating draft.");
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Unexpected error while creating draft after {ElapsedMs} ms.");
                return Problem(statusCode: 500, title: "Unexpected error while creating draft.");
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] Draft input)
        {
            using var _ = BeginRequestScope(new { DraftId = id });

            if (!ModelState.IsValid)
            {
                _log.LogWarning("Update draft {DraftId} rejected: invalid model.", id);
                return ValidationProblem(ModelState);
            }

            var d = await _db.Drafts.FindAsync(id);
            if (d is null)
            {
                _log.LogWarning("Cannot update: draft {DraftId} not found.", id);
                return NotFound(new ProblemDetails { Title = "Draft not found", Status = 404 });
            }

            d.Title = input.Title;
            d.Content = input.Content;
            d.Author = input.Author;
            d.UpdatedAt = DateTime.UtcNow;

            _log.LogDebug("Updating draft {DraftId}. NewTitle={Title} Preview={Preview}",
                          id, d.Title, Preview(d.Content));

            var sw = Stopwatch.StartNew();
            try
            {
                await _db.SaveChangesAsync();
                sw.Stop();

                _log.LogInformation("Draft {DraftId} updated in {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Ok(d);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                sw.Stop();
                _log.LogWarning(ex, "Concurrency conflict updating draft {DraftId} after {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Problem(statusCode: 409, title: "Concurrency conflict while updating draft.");
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Unexpected error updating draft {DraftId} after {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Problem(statusCode: 500, title: "Unexpected error while updating draft.");
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            using var _ = BeginRequestScope(new { DraftId = id });

            var d = await _db.Drafts.FindAsync(id);
            if (d is null)
            {
                _log.LogWarning("Delete ignored: draft {DraftId} not found.", id);
                return NotFound(new ProblemDetails { Title = "Draft not found", Status = 404 });
            }

            var sw = Stopwatch.StartNew();
            try
            {
                _db.Remove(d);
                await _db.SaveChangesAsync();
                sw.Stop();

                _log.LogInformation("Draft {DraftId} deleted in {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return NoContent();
            }
            catch (Exception ex)
            {
                sw.Stop();
                _log.LogError(ex, "Failed to delete draft {DraftId} after {ElapsedMs} ms.", id, sw.ElapsedMilliseconds);
                return Problem(statusCode: 500, title: "Failed to delete draft.");
            }
        }
    }

