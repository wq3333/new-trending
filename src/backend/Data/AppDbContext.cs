using Microsoft.EntityFrameworkCore;
using NewTrending.Entities;

namespace NewTrending.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<TrendingRepo> TrendingRepos => Set<TrendingRepo>();

    public DbSet<Setting> Settings => Set<Setting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TrendingRepo>(entity =>
        {
            entity.ToTable("TrendingRepos");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(200).UseCollation("NOCASE").IsRequired();
            entity.HasIndex(x => x.FullName).IsUnique();
            entity.Property(x => x.Description).HasMaxLength(1000);
            entity.Property(x => x.Language).HasMaxLength(100);
            entity.Property(x => x.Url).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<Setting>(entity =>
        {
            entity.ToTable("Settings");
            entity.HasKey(x => x.Key);
            entity.Property(x => x.Key).HasMaxLength(100);
        });
    }
}
