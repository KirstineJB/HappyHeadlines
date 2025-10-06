using ArticleService.Data;
using Microsoft.EntityFrameworkCore;

namespace ArticleService.Sharding;


public interface IArticleDbContextFactory
{
    ArticleDbContext Create(string region);
}
public class ArticleDbContextFactory : IArticleDbContextFactory
{
    private readonly IDictionary<string, string> _conn;
    private readonly DbContextOptions<ArticleDbContext> _baseOptions = new();

    public ArticleDbContextFactory(IConfiguration config, IWebHostEnvironment env)
    {
        // Pick the right section (appsettings or appsettings.Docker)
        var cs = config.GetSection("ConnectionStrings").GetChildren();
        _conn = cs.ToDictionary(c => c.Key, c => c.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase);
    }

    public ArticleDbContext Create(string region)
    {
        if (!_conn.TryGetValue(region, out var conn) || string.IsNullOrWhiteSpace(conn))
            throw new InvalidOperationException($"No connection string for region '{region}'.");

        var opts = new DbContextOptionsBuilder<ArticleDbContext>().UseSqlServer(conn).Options;
        return new ArticleDbContext(opts);
    }
}