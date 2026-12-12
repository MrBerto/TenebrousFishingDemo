using FishingDemo.Api.Database;
using FishingDemo.Api.Fish;
using FishingDemo.Contracts;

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
            .WithSummary("Every lake fish, for the admin site.");

        admin.MapPut("/fish/{id}", EditFish)
            .RequireAuthorization(AdminRoles.EditFishPolicy)
            .WithSummary("Changes a fish's tint and size range.");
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

    private static async Task<IResult> EditFish(
        string id, FishEdit edit, FishDb db, TimeProvider clock, ILogger<FishEdit> log, CancellationToken cancel)
    {
        var problems = FishEditRules.Problems(edit);
        if (problems.Count > 0)
        {
            log.LogWarning("Edit of fish {FishId} refused: {Fields} broke the rules", id, problems.Keys);
            return Results.ValidationProblem(problems);
        }

        var record = await db.Fish.FindAsync([id], cancel);
        if (record is null)
        {
            log.LogWarning("Edit refused: no fish {FishId}", id);
            return Results.NotFound();
        }

        record.Apply(edit, clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(cancel);

        log.LogInformation(
            "Fish {FishId} edited: tint {Tint}, size {MinSize}-{MaxSize}", id, record.Tint, record.MinSize, record.MaxSize);
        return Results.Ok(record.ToLakeFish());
    }
}
