namespace TenebrousLands.Management.Data.Fishing;

/// <summary>
/// The one row that holds the list's version. A deleted fish leaves no <c>UpdatedAt</c> behind, so the version is
/// kept here, moved forward in the same transaction as every add, edit and delete.
/// </summary>
internal sealed class FishListVersionRecord
{
    public const int OnlyId = 1;

    public int Id { get; set; } = OnlyId;
    public DateTime Version { get; set; }
}
