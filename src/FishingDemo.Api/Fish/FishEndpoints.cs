using FishingDemo.Api.Database;
using FishingDemo.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace FishingDemo.Api.Fish;

public static class FishEndpoints
{
    public static void MapFishEndpoints(this WebApplication app)
    {
        app.MapGet("/fish", GetFishForTheGame)
            .WithName("GetFish")
            .WithSummary("Every lake fish, for the game. Answers 304 when If-None-Match matches the current version.");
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

    public static async Task<FishList> LoadFishList(FishDb db, CancellationToken cancel)
    {
        var records = await db.Fish.AsNoTracking().OrderBy(f => f.Id).ToListAsync(cancel);
        var fish = records.Select(r => r.ToLakeFish()).ToList();
        var version = fish.Count == 0 ? DateTime.MinValue : fish.Max(f => f.UpdatedAt);
        return new FishList { Version = version, Fish = fish };
    }
}

/// <summary>A strong ETag from the list's version, so an unchanged list costs the game one empty 304.</summary>
public static class FishListETag
{
    public static string For(FishList list) => new EntityTagHeaderValue($"\"{list.Version.Ticks}\"").ToString();
}
