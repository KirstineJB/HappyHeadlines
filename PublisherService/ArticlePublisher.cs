using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using Observability;

namespace PublisherService.Services;

public sealed class ArticlePublisher : IDisposable
{
    private readonly ILogger<ArticlePublisher> _log;
    private readonly IConnection _conn;
    private readonly IModel _ch;  

    public ArticlePublisher(ILogger<ArticlePublisher> log)
    {
        _log = log;
        var factory = new ConnectionFactory { HostName = "rabbitmq" };
        _conn = factory.CreateConnection();
        _ch = _conn.CreateModel();  

        _ch.QueueDeclare("articles", durable: true, exclusive: false, autoDelete: false, arguments: null);
    }

    public void Publish(object message)
    {
        using var activity = TraceContext.Source.StartActivity("Publish Article", System.Diagnostics.ActivityKind.Producer);

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));
        var props = _ch.CreateBasicProperties();
        props.Headers ??= new Dictionary<string, object>();

        TraceContext.Inject(props.Headers, activity);

        _ch.BasicPublish(exchange: "", routingKey: "articles", basicProperties: props, body: body);
        _log.LogInformation("Published message to queue 'articles'");
    }

    public void Dispose()
    {
        _ch?.Dispose();
        _conn?.Dispose();
    }
}