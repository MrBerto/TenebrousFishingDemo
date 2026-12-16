using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary><see cref="IFishRepository"/> on <see cref="ManagementDb"/>. One per request, like the context it uses.</summary>
internal sealed class FishRepository(ManagementDb db, TimeProvider clock) : IFishRepository
{
    /// <remarks>Reads the version before the fish; see docs/design-decisions.md, "The version is read before the fish".</remarks>
    public async Task<FishList> LoadListAsync(CancellationToken cancel)
    {
        var version = await db.FishListVersion.AsNoTracking()
            .Where(v => v.Id == FishListVersionRecord.OnlyId)
            .Select(v => v.Version)
            .SingleAsync(cancel);
        var records = await db.Fish.AsNoTracking().OrderBy(f => f.IsCustom).ThenBy(f => f.Id).ToListAsync(cancel);
        return new FishList
        {
            Version = DateTime.SpecifyKind(version, DateTimeKind.Utc),
            Fish = records.Select(r => r.ToFish()).ToList(),
        };
    }

    /// <summary>Tracked, so an <see cref="EditAsync"/> or <see cref="DeleteAsync"/> in the same request finds it without asking again.</summary>
    public async Task<Fish?> FindAsync(string id, CancellationToken cancel) =>
        (await db.Fish.FindAsync([id], cancel))?.ToFish();

    public async Task<bool> IsNameTakenAsync(string name, string? exceptId, CancellationToken cancel)
    {
        var lowerName = FishEditRules.NormalizedName(name).ToLowerInvariant();
        return await db.Fish.AnyAsync(f => f.Id != exceptId && f.Name.ToLower() == lowerName, cancel);
    }

    public async Task<int> CountCustomAsync(CancellationToken cancel) =>
        await db.Fish.CountAsync(f => f.IsCustom, cancel);

    public async Task<Fish> AddCustomAsync(NewCustomFish newFish, CancellationToken cancel)
    {
        var id = await NewCustomIdAsync(cancel);
        var record = await ChangeListAsync(
            version => db.Fish.Add(FishRecord.NewCustom(id, newFish, version)).Entity, cancel);
        return record.ToFish();
    }

    public async Task<Fish?> EditAsync(string id, FishEdit edit, CancellationToken cancel)
    {
        var record = await db.Fish.FindAsync([id], cancel);
        if (record is null)
            return null;

        await ChangeListAsync(version =>
        {
            record.Apply(edit, version);
            return record;
        }, cancel);
        return record.ToFish();
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancel)
    {
        var record = await db.Fish.FindAsync([id], cancel);
        if (record is null)
            return false;

        await ChangeListAsync(_ => db.Fish.Remove(record).Entity, cancel);
        return true;
    }

    /// <summary><c>custom-</c> and 8 random hex digits; drawn again in the unlikely case it is taken.</summary>
    private async Task<string> NewCustomIdAsync(CancellationToken cancel)
    {
        while (true)
        {
            var id = FishRecord.CustomIdPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));
            if (!await db.Fish.AnyAsync(f => f.Id == id, cancel))
                return id;
        }
    }

    /// <summary>
    /// Runs one change to the list and moves the list's version forward, in one transaction.
    /// <paramref name="change"/> receives the new version, to stamp on the fish it touches, and returns that fish.
    /// </summary>
    /// <remarks>The version row stays locked until the change commits; see docs/design-decisions.md, "The list's version is a row of its own".</remarks>
    private async Task<FishRecord> ChangeListAsync(Func<DateTime, FishRecord> change, CancellationToken cancel)
    {
        var nowUtc = clock.GetUtcNow().UtcDateTime;
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var versions = await db.Database.SqlQuery<DateTime>($"""
            UPDATE fish_list_version
            SET "Version" = GREATEST({nowUtc}, "Version" + interval '1 microsecond')
            WHERE "Id" = {FishListVersionRecord.OnlyId}
            RETURNING "Version" AS "Value"
            """).ToListAsync(cancel);
        if (versions.Count != 1)
            throw new InvalidOperationException(
                $"The {FishingModel.ListVersionTable} table has no row {FishListVersionRecord.OnlyId}; run the migrations.");

        var version = DateTime.SpecifyKind(versions[0], DateTimeKind.Utc);
        var changed = change(version);
        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return changed;
    }
}
