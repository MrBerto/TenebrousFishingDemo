using TenebrousLands.Management.Api.Admin;
using TenebrousLands.Management.Contracts.Fishing;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Api.Fishing;

/// <summary>
/// The admin site's fish endpoints: everyone signed in reads the list, only an editor changes it. Each checks the
/// request against <see cref="FishEditRules"/> and leaves the storing to <see cref="IFishRepository"/>.
/// </summary>
public static class FishAdminEndpoints
{
    public static void MapFishAdminEndpoints(this WebApplication app)
    {
        var fishRoutes = app.MapGroup("/admin/fish");

        fishRoutes.MapGet("", GetFish)
            .RequireAuthorization(AdminRoles.ReadPolicy)
            .WithSummary("Every fish, default and custom, for the admin site.");

        fishRoutes.MapPost("", AddCustomFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Adds a custom fish based on one of the base fish.");

        fishRoutes.MapPut("/{id}", EditFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Changes a fish's tint and size range, and a custom fish's name.");

        fishRoutes.MapDelete("/{id}", DeleteCustomFish)
            .RequireAuthorization(AdminRoles.EditPolicy)
            .WithSummary("Deletes a custom fish. The default fish cannot be deleted.");
    }

    private static async Task<FishList> GetFish(IFishRepository fishRepository, CancellationToken cancel) =>
        await fishRepository.LoadListAsync(cancel);

    private static async Task<IResult> AddCustomFish(
        NewCustomFish newFish, IFishRepository fishRepository, ILoggerFactory loggerFactory, CancellationToken cancel)
    {
        var log = LoggerFrom(loggerFactory);
        var problems = FishEditRules.Problems(newFish);
        if (problems.Count == 0 && await fishRepository.IsNameTakenAsync(newFish.Name, exceptId: null, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(newFish.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("New custom fish refused: {Fields} broke the rules", problems.Keys);
            return Results.ValidationProblem(problems);
        }

        var customCount = await fishRepository.CountCustomAsync(cancel);
        if (customCount >= FishEditRules.MostCustomFish)
        {
            log.LogWarning("New custom fish refused: already {CustomCount} custom fish", customCount);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"There are already {FishEditRules.MostCustomFish} custom fish. Delete one before adding another.");
        }

        var added = await fishRepository.AddCustomAsync(newFish, cancel);

        log.LogInformation(
            "Custom fish {FishId} added: {Name} on {BaseId}, tint {Tint}, size {MinSize}-{MaxSize}",
            added.Id, added.Name, added.BaseId, added.Tint, added.MinSize, added.MaxSize);
        return Results.Created($"/admin/fish/{added.Id}", added);
    }

    private static async Task<IResult> EditFish(
        string id, FishEdit edit, IFishRepository fishRepository, ILoggerFactory loggerFactory, CancellationToken cancel)
    {
        var log = LoggerFrom(loggerFactory);
        var current = await fishRepository.FindAsync(id, cancel);
        if (current is null)
            return NoSuchFish(log, "Edit", id);

        var problems = FishEditRules.Problems(edit, current);
        if (problems.Count == 0 && await fishRepository.IsNameTakenAsync(edit.Name, exceptId: id, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(edit.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("Edit of fish {FishId} refused: {Fields} broke the rules", id, problems.Keys);
            return Results.ValidationProblem(problems);
        }

        var edited = await fishRepository.EditAsync(id, edit, cancel);
        if (edited is null)
            return NoSuchFish(log, "Edit", id);

        log.LogInformation(
            "Fish {FishId} edited: {Name}, tint {Tint}, size {MinSize}-{MaxSize}",
            id, edited.Name, edited.Tint, edited.MinSize, edited.MaxSize);
        return Results.Ok(edited);
    }

    private static async Task<IResult> DeleteCustomFish(
        string id, IFishRepository fishRepository, ILoggerFactory loggerFactory, CancellationToken cancel)
    {
        var log = LoggerFrom(loggerFactory);
        var current = await fishRepository.FindAsync(id, cancel);
        if (current is null)
            return NoSuchFish(log, "Delete", id);
        if (!current.IsCustom)
        {
            log.LogWarning("Delete refused: {FishId} is a default fish", id);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"{current.Name} is a default fish. Only custom fish can be deleted.");
        }

        if (!await fishRepository.DeleteAsync(id, cancel))
            return NoSuchFish(log, "Delete", id);

        log.LogInformation("Custom fish {FishId} deleted: {Name}", id, current.Name);
        return Results.NoContent();
    }

    /// <summary>Every handler here logs under this class's name, whatever request or dependency it handles.</summary>
    private static ILogger LoggerFrom(ILoggerFactory loggerFactory) =>
        loggerFactory.CreateLogger(typeof(FishAdminEndpoints));

    private static IResult NoSuchFish(ILogger log, string action, string id)
    {
        log.LogWarning("{Action} refused: no fish {FishId}", action, id);
        return Results.NotFound();
    }

    private static string NameTakenMessage(string name) =>
        $"Another fish is already called {FishEditRules.NormalizedName(name)}.";
}
