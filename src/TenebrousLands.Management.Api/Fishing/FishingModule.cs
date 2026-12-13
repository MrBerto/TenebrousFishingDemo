namespace TenebrousLands.Management.Api.Fishing;

/// <summary>
/// The fishing module: the game's public fish list and the admin site's fish editing. Its records and queries are in
/// the Data project's Fishing folder, its shared classes and rules in the Contracts project's.
/// </summary>
public static class FishingModule
{
    public static void MapFishingModule(this WebApplication app)
    {
        app.MapFishGameEndpoints();
        app.MapFishAdminEndpoints();
    }
}
