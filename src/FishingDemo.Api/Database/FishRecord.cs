using FishingDemo.Contracts;

namespace FishingDemo.Api.Database;

/// <summary>
/// A lake fish as stored. Kept apart from <see cref="LakeFish"/> so the table can change without changing what the
/// game reads.
/// </summary>
public sealed class FishRecord
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Tint { get; set; } = FishTint.None;
    public float MinSize { get; set; }
    public float MaxSize { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static FishRecord From(LakeFish fish) => new()
    {
        Id = fish.Id,
        Name = fish.Name,
        Tint = fish.Tint,
        MinSize = fish.MinSize,
        MaxSize = fish.MaxSize,
        UpdatedAt = fish.UpdatedAt,
    };

    public LakeFish ToLakeFish() => new()
    {
        Id = Id,
        Name = Name,
        Tint = Tint,
        MinSize = MinSize,
        MaxSize = MaxSize,
        UpdatedAt = DateTime.SpecifyKind(UpdatedAt, DateTimeKind.Utc),
    };

    /// <summary>Takes an edit that <see cref="FishEditRules"/> has already accepted.</summary>
    public void Apply(FishEdit edit, DateTime nowUtc)
    {
        Tint = FishTint.Normalized(edit.Tint);
        MinSize = edit.MinSize;
        MaxSize = edit.MaxSize;
        UpdatedAt = nowUtc;
    }
}
