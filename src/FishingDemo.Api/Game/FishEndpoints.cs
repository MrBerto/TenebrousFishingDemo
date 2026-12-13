using FishingDemo.Api.Database;
using FishingDemo.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace FishingDemo.Api.Game;

public static class FishEndpoints
{
    public static void MapFishEndpoints(this WebApplication app)
    {
        app.MapGet("/fish", GetFishForTheGame)
            .WithName("GetFish")
            .WithSummary("Every fish, default and custom, for the game. Answers 304 when If-None-Match matches the current version.");
    }

    private static async Task<IResult> GetFishForTheGame(HttpContext http, FishDb db, CancellationToken cancel)
    {
        var list = await LoadFishList(db, cancel);
        var etag = FishListETag.For(list);

        http.Response.Headers.ETag = etag;
        http.Response.Headers.CacheControl = "no-cache";

        if (http.Request.Headers.IfNoneMatch.Contains(etag))
            return Results.StatusCode(StatusCodes.Status304NotModified);

        return Results.Ok(list);
    }

    /// <summary>
    /// The version is read before the fish. A change that lands in between then pairs newer fish with the older
    /// version, which only costs the game one more download; the other order could pair older fish with the newer
    /// version, and the game would keep the old fish behind a 304.
    /// </summary>
    public static async Task<FishList> LoadFishList(FishDb db, CancellationToken cancel)
    {
        var version = await db.ListVersion.AsNoTracking()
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
}

/// <summary>A strong ETag from the list's version, so an unchanged list costs the game one empty 304.</summary>
public static class FishListETag
{
    public static string For(FishList list) => new EntityTagHeaderValue($"\"{list.Version.Ticks}\"").ToString();
}
