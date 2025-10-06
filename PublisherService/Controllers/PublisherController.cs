using Microsoft.AspNetCore.Mvc;
using PublisherService.Services;

namespace PublisherService.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PublisherController : ControllerBase
{
    private readonly ArticlePublisher _publisher;

    public PublisherController(ILogger<ArticlePublisher> log)
        => _publisher = new ArticlePublisher(log);

    [HttpPost("publish")]
    public IActionResult Publish([FromBody] object dto)
    {
        _publisher.Publish(dto);
        return Accepted(new { status = "queued" });
    }
}