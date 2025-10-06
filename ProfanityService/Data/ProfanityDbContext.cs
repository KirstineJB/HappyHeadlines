using Microsoft.EntityFrameworkCore;
using ProfanityService.Models;

namespace ProfanityService.Data;
public class ProfanityDbContext : DbContext
{
    public ProfanityDbContext(DbContextOptions<ProfanityDbContext> opt) : base(opt) { }
    public DbSet<Word> Words => Set<Word>();
    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Word>(e =>
        {
            e.ToTable("Words");
            e.HasKey(x => x.Id);
            e.Property(x => x.WordText).HasColumnName("Word").HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.WordText).IsUnique();
        });
    }
}