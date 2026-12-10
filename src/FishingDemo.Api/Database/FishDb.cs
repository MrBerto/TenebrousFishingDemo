using FishingDemo.Contracts;
using Microsoft.EntityFrameworkCore;

namespace FishingDemo.Api.Database;

public sealed class FishDb(DbContextOptions<FishDb> options) : DbContext(options)
{
    public DbSet<FishRecord> Fish => Set<FishRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var fish = modelBuilder.Entity<FishRecord>();
        fish.ToTable("lake_fish");
        fish.HasKey(f => f.Id);
        fish.Property(f => f.Id).HasMaxLength(16);
        fish.Property(f => f.Name).HasMaxLength(64);
        fish.Property(f => f.Tint).HasMaxLength(7).IsFixedLength();
        fish.HasData(LakeFishDefaults.All().Select(FishRecord.From));
    }
}
