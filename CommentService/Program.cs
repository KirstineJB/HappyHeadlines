using CommentService.Data;
using CommentService.Cache;
using Microsoft.EntityFrameworkCore;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;
using Prometheus;
using StackExchange.Redis;
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);
var serviceName = "CommentService";


builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


var redisConn = builder.Configuration.GetSection("Redis")["Connection"] ?? "redis:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));
builder.Services.AddSingleton<ICommentCache, RedisCommentCache>();


builder.Services.AddDbContext<CommentDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("CommentDatabase")));


static IAsyncPolicy<HttpResponseMessage> GetPolicy() =>
    HttpPolicyExtensions
        .HandleTransientHttpError()
        .OrResult(r => (int)r.StatusCode >= 500)
        .Or<TimeoutRejectedException>()
        .WaitAndRetryAsync(2, i => TimeSpan.FromMilliseconds(200 * i))
        .WrapAsync(HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(2, TimeSpan.FromSeconds(15)));

builder.Services.AddHttpClient("Profanity", c =>
{
    c.BaseAddress = new Uri(Environment.GetEnvironmentVariable("PROFANITY_BASE")
                            ?? "http://profanity-service:8080/");
    c.Timeout = TimeSpan.FromSeconds(2.5);
    c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddPolicyHandler(GetPolicy());


builder.Services.AddHealthChecks();

var app = builder.Build();


if (app.Environment.IsDevelopment() ||
    string.Equals(Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"), "Docker", StringComparison.OrdinalIgnoreCase))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Instance"] = Environment.GetEnvironmentVariable("INSTANCE_NAME")
        ?? Environment.MachineName;
    await next();
});

app.UseRouting();
app.UseHttpMetrics();
app.UseAuthorization();

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapMetrics();         
    endpoints.MapHealthChecks("/health");
});

app.Run();