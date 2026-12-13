using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary>
/// The fishing module's data: the only way the API reads or changes the fish list. It speaks the shared contract
/// classes, never the stored records, and every change moves the list's version forward. Checking a change against
/// <see cref="FishEditRules"/> is the caller's job; the repository stores what it is given.
/// </summary>
public interface IFishRepository
{
    /// <summary>Every fish, default first, with the list's version.</summary>
    Task<FishList> LoadListAsync(CancellationToken cancel);

    Task<Fish?> FindAsync(string id, CancellationToken cancel);

    /// <summary>Names are compared without case, so "Gold Carp" and "gold carp" are not two fish.</summary>
    Task<bool> IsNameTakenAsync(string name, string? exceptId, CancellationToken cancel);

    Task<int> CountCustomAsync(CancellationToken cancel);

    /// <summary>Adds a custom fish with a new <c>custom-</c> id.</summary>
    Task<Fish> AddCustomAsync(NewCustomFish newFish, CancellationToken cancel);

    /// <summary>The edited fish, or null when there is no fish <paramref name="id"/>.</summary>
    Task<Fish?> EditAsync(string id, FishEdit edit, CancellationToken cancel);

    /// <summary>False when there is no fish <paramref name="id"/>. Only a custom fish may be deleted: check first.</summary>
    Task<bool> DeleteAsync(string id, CancellationToken cancel);
}
