using TenebrousLands.Management.Api.Admin;
using TenebrousLands.Management.Contracts.Fishing;
using TenebrousLands.Management.Data;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Api.Fishing;

/// <summary>The admin site's fish endpoints: everyone signed in reads the list, only an editor changes it.</summary>
public static class FishAdminEndpoints
{
    public static void MapFishAdminEndpoints(this WebApplication app)
    {
        var fish = app.MapGroup("/admin/fish");

        fish.MapGet("", GetFish)
            .RequireAuthorization(AdminRoles.ReadPolicy)
            .WithSummary("Every fish, default and custom, for the admin site.");

        fish.MapPost("", AddCustomFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Adds a custom fish based on one of the base fish.");

        fish.MapPut("/{id}", EditFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Changes a fish's tint and size range, and a custom fish's name.");

        fish.MapDelete("/{id}", DeleteCustomFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Deletes a custom fish. The default fish cannot be deleted.");
    }

    private static async Task<FishList> GetFish(ManagementDb db, CancellationToken cancel) =>
        await db.LoadFishListAsync(cancel);

    private static async Task<IResult> AddCustomFish(
        NewCustomFish newFish, ManagementDb db, TimeProvider clock, ILogger<NewCustomFish> log, CancellationToken cancel)
    {
        var problems = FishEditRules.Problems(newFish);
        if (problems.Count == 0 && await db.IsFishNameTakenAsync(newFish.Name, exceptId: null, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(newFish.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("New custom fish refused: {Fields} broke the rules", problems.Keys);
            return Results.ValidationProblem(problems);
        }

        var customCount = await db.CountCustomFishAsync(cancel);
        if (customCount >= FishEditRules.MostCustomFish)
        {
            log.LogWarning("New custom fish refused: already {CustomCount} custom fish", customCount);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"There are already {FishEditRules.MostCustomFish} custom fish. Delete one before adding another.");
        }

        var record = await db.AddCustomFishAsync(newFish, clock.GetUtcNow().UtcDateTime, cancel);

        log.LogInformation(
            "Custom fish {FishId} added: {Name} on {BaseId}, tint {Tint}, size {MinSize}-{MaxSize}",
            record.Id, record.Name, record.BaseId, record.Tint, record.MinSize, record.MaxSize);
        return Results.Created($"/admin/fish/{record.Id}", record.ToFish());
    }

    private static async Task<IResult> EditFish(
        string id, FishEdit edit, ManagementDb db, TimeProvider clock, ILogger<FishEdit> log, CancellationToken cancel)
    {
        var record = await db.FindFishAsync(id, cancel);
        if (record is null)
        {
            log.LogWarning("Edit refused: no fish {FishId}", id);
            return Results.NotFound();
        }

        var problems = FishEditRules.Problems(edit, record.ToFish());
        if (problems.Count == 0 && await db.IsFishNameTakenAsync(edit.Name, exceptId: id, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(edit.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("Edit of fish {FishId} refused: {Fields} broke the rules", id, problems.Keys);
            return Results.ValidationProblem(problems);
        }

        await db.EditFishAsync(record, edit, clock.GetUtcNow().UtcDateTime, cancel);

        log.LogInformation(
            "Fish {FishId} edited: {Name}, tint {Tint}, size {MinSize}-{MaxSize}",
            id, record.Name, record.Tint, record.MinSize, record.MaxSize);
        return Results.Ok(record.ToFish());
    }

    private static async Task<IResult> DeleteCustomFish(
        string id, ManagementDb db, TimeProvider clock, ILogger<FishRecord> log, CancellationToken cancel)
    {
        var record = await db.FindFishAsync(id, cancel);
        if (record is null)
        {
            log.LogWarning("Delete refused: no fish {FishId}", id);
            return Results.NotFound();
        }
        if (!record.IsCustom)
        {
            log.LogWarning("Delete refused: {FishId} is a default fish", id);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"{record.Name} is a default fish. Only custom fish can be deleted.");
        }

        await db.DeleteFishAsync(record, clock.GetUtcNow().UtcDateTime, cancel);

        log.LogInformation("Custom fish {FishId} deleted: {Name}", id, record.Name);
        return Results.NoContent();
    }

    private static string NameTakenMessage(string name) =>
        $"Another fish is already called {FishEditRules.NormalizedName(name)}.";
}
