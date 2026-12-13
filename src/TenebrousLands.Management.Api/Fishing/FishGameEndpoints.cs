using Microsoft.Net.Http.Headers;
using TenebrousLands.Management.Contracts.Fishing;
using TenebrousLands.Management.Data;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Api.Fishing;

/// <summary>What the game reads. Public: the list holds nothing the game does not show anyway.</summary>
public static class FishGameEndpoints
{
    public static void MapFishGameEndpoints(this WebApplication app)
    {
        app.MapGet("/fish", GetFishForTheGame)
            .WithName("GetFish")
            .WithSummary("Every fish, default and custom, for the game. Answers 304 when If-None-Match matches the current version.");
    }

    private static async Task<IResult> GetFishForTheGame(HttpContext http, ManagementDb db, CancellationToken cancel)
    {
        var list = await db.LoadFishListAsync(cancel);
        var etag = FishListETag.For(list);

        http.Response.Headers.ETag = etag;
        http.Response.Headers.CacheControl = "no-cache";

        if (http.Request.Headers.IfNoneMatch.Contains(etag))
            return Results.StatusCode(StatusCodes.Status304NotModified);

        return Results.Ok(list);
    }
}

/// <summary>A strong ETag from the list's version, so an unchanged list costs the game one empty 304.</summary>
public static class FishListETag
{
    public static string For(FishList list) => new EntityTagHeaderValue($"\"{list.Version.Ticks}\"").ToString();
}
