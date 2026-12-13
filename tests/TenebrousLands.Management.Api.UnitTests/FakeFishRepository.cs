using TenebrousLands.Management.Contracts.Fishing;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Api.UnitTests;

/// <summary>
/// <see cref="IFishRepository"/> in memory, starting with the default fish. It records every change it is asked to
/// make, and can play out what a real database does at awkward moments: a fish deleted by someone else between the
/// endpoint's check and its change, or the database failing outright.
/// </summary>
public sealed class FakeFishRepository : IFishRepository
{
    private readonly List<Fish> _allFish = FishDefaults.All();
    private DateTime _version = FishDefaults.Version;
    private int _nextCustomId = 1;

    /// <summary>Every change made, in order, such as <c>edit fish2</c>.</summary>
    public List<string> Changes { get; } = [];

    /// <summary>When set, the next edit or delete finds the fish already gone, as if another editor deleted it.</summary>
    public bool FishVanishesBeforeTheChange { get; set; }

    /// <summary>When set, every call throws it, as an unreachable database would.</summary>
    public Exception? Failure { get; set; }

    public DateTime Version => _version;

    public Task<FishList> LoadListAsync(CancellationToken cancel)
    {
        ThrowIfFailing();
        var ordered = _allFish.OrderBy(f => f.IsCustom).ThenBy(f => f.Id, StringComparer.Ordinal).Select(Copy).ToList();
        return Task.FromResult(new FishList { Version = _version, Fish = ordered });
    }

    public Task<Fish?> FindAsync(string id, CancellationToken cancel)
    {
        ThrowIfFailing();
        return Task.FromResult(Find(id) is { } fish ? Copy(fish) : null);
    }

    public Task<bool> IsNameTakenAsync(string name, string? exceptId, CancellationToken cancel)
    {
        ThrowIfFailing();
        var normalized = FishEditRules.NormalizedName(name);
        return Task.FromResult(_allFish.Any(f =>
            f.Id != exceptId && string.Equals(f.Name, normalized, StringComparison.OrdinalIgnoreCase)));
    }

    public Task<int> CountCustomAsync(CancellationToken cancel)
    {
        ThrowIfFailing();
        return Task.FromResult(_allFish.Count(f => f.IsCustom));
    }

    public Task<Fish> AddCustomAsync(NewCustomFish newFish, CancellationToken cancel)
    {
        ThrowIfFailing();
        var baseFish = BaseFishCatalog.Find(newFish.BaseId)
            ?? throw new InvalidOperationException($"The endpoint let through an unknown base fish '{newFish.BaseId}'.");
        var fish = new Fish
        {
            Id = $"custom-{_nextCustomId++:x8}",
            BaseId = baseFish.Id,
            IsCustom = true,
            Categories = baseFish.Categories(),
        };
        Apply(fish, newFish.AsEdit());
        _allFish.Add(fish);
        Changes.Add($"add {fish.Id}");
        return Task.FromResult(Copy(fish));
    }

    public Task<Fish?> EditAsync(string id, FishEdit edit, CancellationToken cancel)
    {
        ThrowIfFailing();
        if (VanishIfAsked(id) || Find(id) is not { } fish)
            return Task.FromResult<Fish?>(null);

        Apply(fish, edit);
        Changes.Add($"edit {id}");
        return Task.FromResult<Fish?>(Copy(fish));
    }

    public Task<bool> DeleteAsync(string id, CancellationToken cancel)
    {
        ThrowIfFailing();
        if (VanishIfAsked(id) || Find(id) is not { } fish)
            return Task.FromResult(false);

        _allFish.Remove(fish);
        _version = _version.AddTicks(10);
        Changes.Add($"delete {id}");
        return Task.FromResult(true);
    }

    private Fish? Find(string id) => _allFish.SingleOrDefault(f => f.Id == id);

    private bool VanishIfAsked(string id)
    {
        if (!FishVanishesBeforeTheChange)
            return false;
        _allFish.RemoveAll(f => f.Id == id);
        FishVanishesBeforeTheChange = false;
        return true;
    }

    /// <summary>As the real repository does: the edit is stored normalized, and the list's version moves forward.</summary>
    private void Apply(Fish fish, FishEdit edit)
    {
        _version = _version.AddTicks(10);
        fish.Name = FishEditRules.NormalizedName(edit.Name);
        fish.Tint = FishTint.Normalized(edit.Tint);
        fish.MinSize = edit.MinSize;
        fish.MaxSize = edit.MaxSize;
        fish.UpdatedAt = _version;
    }

    /// <summary>Callers get copies, as they would from a database, so a test sees only what was stored.</summary>
    private static Fish Copy(Fish fish) => new()
    {
        Id = fish.Id,
        Name = fish.Name,
        BaseId = fish.BaseId,
        IsCustom = fish.IsCustom,
        Categories = [.. fish.Categories],
        Tint = fish.Tint,
        MinSize = fish.MinSize,
        MaxSize = fish.MaxSize,
        UpdatedAt = fish.UpdatedAt,
    };

    private void ThrowIfFailing()
    {
        if (Failure is not null)
            throw Failure;
    }
}
