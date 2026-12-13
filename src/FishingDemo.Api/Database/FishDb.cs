using FishingDemo.Contracts;
using Microsoft.EntityFrameworkCore;

namespace FishingDemo.Api.Database;

public sealed class FishDb(DbContextOptions<FishDb> options) : DbContext(options)
{
    public const string FishTable = "lake_fish";
    public const string ListVersionTable = "fish_list_version";

    public DbSet<FishRecord> Fish => Set<FishRecord>();
    public DbSet<FishListVersionRecord> ListVersion => Set<FishListVersionRecord>();

    /// <summary>
    /// Runs one change to the list and moves the list's version forward, in one transaction. The version row stays
    /// locked until the change commits, so two changes at once get two different versions, each later than the last.
    /// <paramref name="change"/> receives the new version, to stamp on the fish it touches, and returns that fish.
    /// </summary>
    public async Task<FishRecord> ChangeListAsync(DateTime nowUtc, Func<DateTime, FishRecord> change, CancellationToken cancel)
    {
        await using var transaction = await Database.BeginTransactionAsync(cancel);
        var versions = await Database.SqlQuery<DateTime>($"""
            UPDATE fish_list_version
            SET "Version" = GREATEST({nowUtc}, "Version" + interval '1 microsecond')
            WHERE "Id" = {FishListVersionRecord.OnlyId}
            RETURNING "Version" AS "Value"
            """).ToListAsync(cancel);
        if (versions.Count != 1)
            throw new InvalidOperationException($"The {ListVersionTable} table has no row {FishListVersionRecord.OnlyId}; run the migrations.");

        var version = DateTime.SpecifyKind(versions[0], DateTimeKind.Utc);
        var changed = change(version);
        await SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return changed;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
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
