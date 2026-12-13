using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary>
/// Every read and change of the fish list. A change moves the list's version forward in the same transaction, so the
/// callers check the rules and never touch the tables themselves.
/// </summary>
public static class FishListQueries
{
    /// <summary>
    /// The version is read before the fish. A change that lands in between then pairs newer fish with the older
    /// version, which only costs the game one more download; the other order could pair older fish with the newer
    /// version, and the game would keep the old fish behind a 304.
    /// </summary>
    public static async Task<FishList> LoadFishListAsync(this ManagementDb db, CancellationToken cancel)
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

    /// <summary>The fish to edit or delete, tracked so <see cref="EditFishAsync"/> and <see cref="DeleteFishAsync"/> can save it.</summary>
    public static async Task<FishRecord?> FindFishAsync(this ManagementDb db, string id, CancellationToken cancel) =>
        await db.Fish.FindAsync([id], cancel);

    /// <summary>Names are compared without case, so "Gold Carp" and "gold carp" are not two fish.</summary>
    public static async Task<bool> IsFishNameTakenAsync(
        this ManagementDb db, string name, string? exceptId, CancellationToken cancel)
    {
        var lowerName = FishEditRules.NormalizedName(name).ToLowerInvariant();
        return await db.Fish.AnyAsync(f => f.Id != exceptId && f.Name.ToLower() == lowerName, cancel);
    }

    public static async Task<int> CountCustomFishAsync(this ManagementDb db, CancellationToken cancel) =>
        await db.Fish.CountAsync(f => f.IsCustom, cancel);

    /// <summary>Adds a custom fish that <see cref="FishEditRules"/> has already accepted, with a new id.</summary>
    public static async Task<FishRecord> AddCustomFishAsync(
        this ManagementDb db, NewCustomFish newFish, DateTime nowUtc, CancellationToken cancel)
    {
        var id = await NewCustomFishIdAsync(db, cancel);
        return await db.ChangeFishListAsync(
            nowUtc, version => db.Fish.Add(FishRecord.NewCustom(id, newFish, version)).Entity, cancel);
    }

    /// <summary>Applies an edit that <see cref="FishEditRules"/> has already accepted to a fish from <see cref="FindFishAsync"/>.</summary>
    public static async Task EditFishAsync(
        this ManagementDb db, FishRecord record, FishEdit edit, DateTime nowUtc, CancellationToken cancel) =>
        await db.ChangeFishListAsync(nowUtc, version =>
        {
            record.Apply(edit, version);
            return record;
        }, cancel);

    /// <summary>Deletes a fish from <see cref="FindFishAsync"/>. Checking that it is a custom fish is the caller's.</summary>
    public static async Task DeleteFishAsync(
        this ManagementDb db, FishRecord record, DateTime nowUtc, CancellationToken cancel) =>
        await db.ChangeFishListAsync(nowUtc, _ => db.Fish.Remove(record).Entity, cancel);

    /// <summary><c>custom-</c> and 8 random hex digits; drawn again in the unlikely case it is taken.</summary>
    private static async Task<string> NewCustomFishIdAsync(ManagementDb db, CancellationToken cancel)
    {
        while (true)
        {
            var id = FishRecord.CustomIdPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));
            if (!await db.Fish.AnyAsync(f => f.Id == id, cancel))
                return id;
        }
    }

    /// <summary>
    /// Runs one change to the list and moves the list's version forward, in one transaction. The version row stays
    /// locked until the change commits, so two changes at once get two different versions, each later than the last.
    /// <paramref name="change"/> receives the new version, to stamp on the fish it touches, and returns that fish.
    /// </summary>
    private static async Task<FishRecord> ChangeFishListAsync(
        this ManagementDb db, DateTime nowUtc, Func<DateTime, FishRecord> change, CancellationToken cancel)
    {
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
