using Prometheus;
using StackExchange.Redis;
using ArticleService.Sharding;
using ArticleService.Services;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Extensions.Propagators;
using B3Propagator = OpenTelemetry.Extensions.Propagators.B3Propagator;

var builder = WebApplication.CreateBuilder(args);
var serviceName = "ArticleService";

// ----- Services -----
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<IArticleDbContextFactory, ArticleDbContextFactory>();

// Redis
var redisConn = builder.Configuration.GetSection("Redis")["Connection"] ?? "redis:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));
builder.Services.AddSingleton<IArticleCache, RedisArticleCache>();

// Background warm-up
builder.Services.AddHostedService<ArticleCacheWarmupService>();
builder.Services.AddHostedService<ArticleService.Services.ArticleConsumer>();

// Prometheus & health checks
builder.Services.AddHealthChecks();

// OpenTelemetry
builder.Services.AddOpenTelemetry()
    .WithTracing(t => t
        .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(serviceName))
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("HappyHeadlines.Messaging")
        .AddZipkinExporter(o => o.Endpoint = new Uri("http://zipkin:9411/api/v2/spans")));

var app = builder.Build();

// ----- Middleware order matters -----
if (app.Environment.IsDevelopment() ||
    string.Equals(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"), "Docker", StringComparison.OrdinalIgnoreCase))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();

// Expose default metrics for all requests
app.UseHttpMetrics();

app.UseAuthorization();

// Explicit endpoint mapping block
app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapMetrics();      // ?? This is critical
    endpoints.MapHealthChecks("/health");
});

app.Run();
