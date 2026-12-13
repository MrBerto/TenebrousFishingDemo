using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary>The fishing module's tables, and the default fish they start with.</summary>
public static class FishingModel
{
    public const string FishTable = "lake_fish";
    public const string ListVersionTable = "fish_list_version";

    public static void AddFishing(this ModelBuilder modelBuilder)
    {
        var fish = modelBuilder.Entity<FishRecord>();
        fish.ToTable(FishTable);
        fish.HasKey(f => f.Id);
        fish.Property(f => f.Id).HasMaxLength(16);
        fish.Property(f => f.Name).HasMaxLength(64);
        fish.HasIndex(f => f.Name).IsUnique();
        fish.Property(f => f.BaseId).HasMaxLength(16);
        fish.Property(f => f.Tint).HasMaxLength(7).IsFixedLength();
        fish.HasData(FishDefaults.All().Select(FishRecord.From));

        var listVersion = modelBuilder.Entity<FishListVersionRecord>();
        listVersion.ToTable(ListVersionTable);
        listVersion.HasKey(v => v.Id);
        listVersion.Property(v => v.Id).ValueGeneratedNever();
        listVersion.HasData(new FishListVersionRecord { Version = FishDefaults.Version });
    }
}
