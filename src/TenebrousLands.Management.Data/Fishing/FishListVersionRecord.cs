namespace TenebrousLands.Management.Data.Fishing;

/// <summary>The one row that holds the list's version.</summary>
/// <remarks>Why it is a row of its own: docs/design-decisions.md, "The list's version is a row of its own".</remarks>
internal sealed class FishListVersionRecord
{
    public const int OnlyId = 1;

    public int Id { get; set; } = OnlyId;
    public DateTime Version { get; set; }
}
