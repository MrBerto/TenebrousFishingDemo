using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Data.Fishing;

/// <summary>
/// A fish as stored, default or custom. Kept apart from <see cref="Fish"/> so the table can change without
/// changing what the game reads.
/// </summary>
internal sealed class FishRecord
{
    public const string CustomIdPrefix = "custom-";

    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string BaseId { get; set; } = string.Empty;
    public bool IsCustom { get; set; }
    public string Tint { get; set; } = FishTint.None;
    public float MinSize { get; set; }
    public float MaxSize { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static FishRecord From(Fish fish) => new()
    {
        Id = fish.Id,
        Name = fish.Name,
        BaseId = fish.BaseId,
        IsCustom = fish.IsCustom,
        Tint = fish.Tint,
        MinSize = fish.MinSize,
        MaxSize = fish.MaxSize,
        UpdatedAt = fish.UpdatedAt,
    };

    /// <summary>Takes a new fish that <see cref="FishEditRules"/> has already accepted.</summary>
    public static FishRecord NewCustom(string id, NewCustomFish fish, DateTime version)
    {
        var record = new FishRecord { Id = id, BaseId = fish.BaseId, IsCustom = true };
        record.Apply(fish.AsEdit(), version);
        return record;
    }

    public Fish ToFish()
    {
        var baseFish = BaseFishCatalog.Find(BaseId)
            ?? throw new InvalidOperationException($"Fish {Id} is stored with base fish '{BaseId}', which the catalog does not have.");
        return new Fish
        {
            Id = Id,
            Name = Name,
            BaseId = BaseId,
            IsCustom = IsCustom,
            Categories = baseFish.Categories(),
            Tint = Tint,
            MinSize = MinSize,
            MaxSize = MaxSize,
            UpdatedAt = DateTime.SpecifyKind(UpdatedAt, DateTimeKind.Utc),
        };
    }

    /// <summary>Takes an edit that <see cref="FishEditRules"/> has already accepted.</summary>
    public void Apply(FishEdit edit, DateTime version)
    {
        Name = FishEditRules.NormalizedName(edit.Name);
        Tint = FishTint.Normalized(edit.Tint);
        MinSize = edit.MinSize;
        MaxSize = edit.MaxSize;
        UpdatedAt = version;
    }
}
