using System.Security.Cryptography;
using FishingDemo.Api.Database;
using FishingDemo.Api.Game;
using FishingDemo.Contracts;
using Microsoft.EntityFrameworkCore;

namespace FishingDemo.Api.Admin;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var admin = app.MapGroup("/admin");

        admin.MapPost("/login", SignIn)
            .AllowAnonymous()
            .RequireRateLimiting(AdminSignIn.LoginRateLimitPolicy)
            .WithSummary("Exchanges the admin's username and password for an editor bearer token.");

        admin.MapPost("/guest", SignInAsGuest)
            .AllowAnonymous()
            .RequireRateLimiting(AdminSignIn.GuestRateLimitPolicy)
            .WithSummary("A read-only guest bearer token, without a password.");

        admin.MapGet("/fish", GetFish)
            .RequireAuthorization(AdminRoles.ReadFishPolicy)
            .WithSummary("Every fish, default and custom, for the admin site.");

        admin.MapPost("/fish", AddCustomFish)
            .RequireAuthorization(AdminRoles.EditFishPolicy)
            .WithSummary("Adds a custom fish based on one of the base fish.");

        admin.MapPut("/fish/{id}", EditFish)
            .RequireAuthorization(AdminRoles.EditFishPolicy)
            .WithSummary("Changes a fish's tint and size range, and a custom fish's name.");

        admin.MapDelete("/fish/{id}", DeleteCustomFish)
            .RequireAuthorization(AdminRoles.EditFishPolicy)
            .WithSummary("Deletes a custom fish. The default fish cannot be deleted.");
    }

    private static IResult SignIn(AdminLogin login, AdminSignIn signIn, ILogger<AdminSignIn> log)
    {
        var token = signIn.TrySignIn(login);
        if (token is null)
        {
            log.LogWarning("Admin sign-in refused: wrong username or password");
            return Results.Unauthorized();
        }
        return Results.Ok(token);
    }

    private static AdminToken SignInAsGuest(AdminSignIn signIn, ILogger<AdminSignIn> log)
    {
        log.LogInformation("Guest signed in, read only");
        return signIn.SignInAsGuest();
    }

    private static async Task<FishList> GetFish(FishDb db, CancellationToken cancel) =>
        await FishEndpoints.LoadFishList(db, cancel);

    private static async Task<IResult> AddCustomFish(
        NewCustomFish newFish, FishDb db, TimeProvider clock, ILogger<NewCustomFish> log, CancellationToken cancel)
    {
        var problems = FishEditRules.Problems(newFish);
        if (problems.Count == 0 && await NameIsTaken(db, newFish.Name, exceptId: null, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(newFish.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("New custom fish refused: {Fields} broke the rules", problems.Keys);
            return Results.ValidationProblem(problems);
        }

        var customCount = await db.Fish.CountAsync(f => f.IsCustom, cancel);
        if (customCount >= FishEditRules.MostCustomFish)
        {
            log.LogWarning("New custom fish refused: already {CustomCount} custom fish", customCount);
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: $"There are already {FishEditRules.MostCustomFish} custom fish. Delete one before adding another.");
        }

        var id = await NewCustomId(db, cancel);
        var record = await db.ChangeListAsync(
            clock.GetUtcNow().UtcDateTime, version => db.Fish.Add(FishRecord.NewCustom(id, newFish, version)).Entity, cancel);

        log.LogInformation(
            "Custom fish {FishId} added: {Name} on {BaseId}, tint {Tint}, size {MinSize}-{MaxSize}",
            id, record.Name, record.BaseId, record.Tint, record.MinSize, record.MaxSize);
        return Results.Created($"/admin/fish/{id}", record.ToFish());
    }

    private static async Task<IResult> EditFish(
        string id, FishEdit edit, FishDb db, TimeProvider clock, ILogger<FishEdit> log, CancellationToken cancel)
    {
        var record = await db.Fish.FindAsync([id], cancel);
        if (record is null)
        {
            log.LogWarning("Edit refused: no fish {FishId}", id);
            return Results.NotFound();
        }

        var problems = FishEditRules.Problems(edit, record.ToFish());
        if (problems.Count == 0 && await NameIsTaken(db, edit.Name, exceptId: id, cancel))
            problems[FishEditRules.NameField] = [NameTakenMessage(edit.Name)];
        if (problems.Count > 0)
        {
            log.LogWarning("Edit of fish {FishId} refused: {Fields} broke the rules", id, problems.Keys);
            return Results.ValidationProblem(problems);
        }

        await db.ChangeListAsync(clock.GetUtcNow().UtcDateTime, version =>
        {
            record.Apply(edit, version);
            return record;
        }, cancel);

        log.LogInformation(
            "Fish {FishId} edited: {Name}, tint {Tint}, size {MinSize}-{MaxSize}",
            id, record.Name, record.Tint, record.MinSize, record.MaxSize);
        return Results.Ok(record.ToFish());
    }

    private static async Task<IResult> DeleteCustomFish(
        string id, FishDb db, TimeProvider clock, ILogger<FishRecord> log, CancellationToken cancel)
    {
        var record = await db.Fish.FindAsync([id], cancel);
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

        await db.ChangeListAsync(clock.GetUtcNow().UtcDateTime, _ => db.Fish.Remove(record).Entity, cancel);

        log.LogInformation("Custom fish {FishId} deleted: {Name}", id, record.Name);
        return Results.NoContent();
    }

    /// <summary>Names are compared without case, so "Gold Carp" and "gold carp" are not two fish.</summary>
    private static async Task<bool> NameIsTaken(FishDb db, string name, string? exceptId, CancellationToken cancel)
    {
        var lowerName = FishEditRules.NormalizedName(name).ToLowerInvariant();
        return await db.Fish.AnyAsync(f => f.Id != exceptId && f.Name.ToLower() == lowerName, cancel);
    }

    private static string NameTakenMessage(string name) =>
        $"Another fish is already called {FishEditRules.NormalizedName(name)}.";

    /// <summary><c>custom-</c> and 8 random hex digits; drawn again in the unlikely case it is taken.</summary>
    private static async Task<string> NewCustomId(FishDb db, CancellationToken cancel)
    {
        while (true)
        {
            var id = FishRecord.CustomIdPrefix + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4));
            if (!await db.Fish.AnyAsync(f => f.Id == id, cancel))
                return id;
        }
    }
}
