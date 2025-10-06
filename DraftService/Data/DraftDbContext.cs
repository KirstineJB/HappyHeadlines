using Microsoft.EntityFrameworkCore;
using DraftService.Models;

namespace DraftService.Data;

public class DraftDbContext : DbContext
{
    public DraftDbContext(DbContextOptions<DraftDbContext> options) : base(options) { }

    public DbSet<Draft> Drafts => Set<Draft>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Draft>().ToTable("Drafts").HasKey(d => d.Id);
        mb.Entity<Draft>().Property(d => d.Title).HasMaxLength(200).IsRequired();
        mb.Entity<Draft>().Property(d => d.Author).HasMaxLength(100);
        mb.Entity<Draft>().HasIndex(d => d.UpdatedAt);
    }
}
