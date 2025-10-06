using System.Text;
using System.Text.Json;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using ArticleService.Data;
using ArticleService.Models;
using Observability; 

namespace ArticleService.Services;

public sealed class ArticleConsumer : BackgroundService
{
    private readonly IServiceProvider _sp;
    private readonly ILogger<ArticleConsumer> _log;
    private IConnection? _conn;
    private IModel? _ch;   

    public ArticleConsumer(IServiceProvider sp, ILogger<ArticleConsumer> log)
    {
        _sp = sp;
        _log = log;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = "rabbitmq" };
        _conn = factory.CreateConnection();
        _ch = _conn.CreateModel();  

        _ch.QueueDeclare(queue: "articles", durable: true, exclusive: false, autoDelete: false, arguments: null);

        var consumer = new AsyncEventingBasicConsumer(_ch);
        consumer.Received += async (_, ea) =>
        {
            using var activity = TraceContext.StartConsumerActivity("Consume Article", ea.BasicProperties?.Headers);

            var json = Encoding.UTF8.GetString(ea.Body.ToArray());
            ArticleDto? dto = null;
            try
            {
                dto = JsonSerializer.Deserialize<ArticleDto>(json);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Invalid message JSON");
                _ch.BasicAck(ea.DeliveryTag, false);
                return;
            }

            if (dto == null)
            {
                _log.LogWarning("Message deserialized to null");
                _ch.BasicAck(ea.DeliveryTag, false);
                return;
            }

            using var scope = _sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ArticleDbContext>();

            var entity = new Article
            {
                Id = dto.Id != Guid.Empty ? dto.Id : Guid.NewGuid(),
                Title = dto.Title,
                Content = dto.Content,
                Author = dto.Author,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                PublishedAt = DateTime.UtcNow
            };

            db.Add(entity);
            await db.SaveChangesAsync(stoppingToken);

            _log.LogInformation("Saved article {Id} - {Title}", entity.Id, entity.Title);
            _ch.BasicAck(ea.DeliveryTag, false);
        };

        _ch.BasicConsume(queue: "articles", autoAck: false, consumer);
        _log.LogInformation("ArticleConsumer started.");
        return Task.CompletedTask;
    }

    public override void Dispose()
    {
        _ch?.Dispose();
        _conn?.Dispose();
        base.Dispose();
    }
}

public record ArticleDto(Guid Id, string Title, string Content, string Author);