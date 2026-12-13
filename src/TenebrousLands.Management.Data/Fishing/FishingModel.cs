using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary>The fishing module's tables, and the default fish they start with.</summary>
internal static class FishingModel
{
    public const string FishTable = "lake_fish";
    public const string ListVersionTable = "fish_list_version";

    public static void AddFishing(this ModelBuilder modelBuilder)
    {
        var fishEntity = modelBuilder.Entity<FishRecord>();
        fishEntity.ToTable(FishTable);
        fishEntity.HasKey(f => f.Id);
        fishEntity.Property(f => f.Id).HasMaxLength(16);
        fishEntity.Property(f => f.Name).HasMaxLength(64);
        fishEntity.HasIndex(f => f.Name).IsUnique();
        fishEntity.Property(f => f.BaseId).HasMaxLength(16);
        fishEntity.Property(f => f.Tint).HasMaxLength(7).IsFixedLength();
        fishEntity.HasData(FishDefaults.All().Select(FishRecord.From));

        var listVersionEntity = modelBuilder.Entity<FishListVersionRecord>();
        listVersionEntity.ToTable(ListVersionTable);
        listVersionEntity.HasKey(v => v.Id);
        listVersionEntity.Property(v => v.Id).ValueGeneratedNever();
        listVersionEntity.HasData(new FishListVersionRecord { Version = FishDefaults.Version });
    }
}
