using CommentService.Models;
using Microsoft.EntityFrameworkCore;

namespace CommentService.Data;
public class CommentDbContext : DbContext
{
    public CommentDbContext(DbContextOptions<CommentDbContext> opt) : base(opt) { }
    public DbSet<Comment> Comments => Set<Comment>();
    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Comment>(e =>
        {
            e.ToTable("Comments");
            e.HasKey(x => x.Id);
            e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => new { x.ArticleId, x.CreatedAt });
        });
    }
}