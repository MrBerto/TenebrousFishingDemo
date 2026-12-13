using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Data;

/// <summary>
/// The one database every module shares. Each module keeps its records, its table mapping and its queries in its own
/// folder, such as Fishing/, and adds its mapping in <see cref="OnModelCreating"/>.
/// </summary>
public sealed class ManagementDb(DbContextOptions<ManagementDb> options) : DbContext(options)
{
    internal DbSet<FishRecord> Fish => Set<FishRecord>();
    internal DbSet<FishListVersionRecord> FishListVersion => Set<FishListVersionRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.AddFishing();
    }
}
