namespace TenebrousLands.Management.Api.Admin;

/// <summary>The admin site's sign-in, shared by every module: an editor token with the password, a guest token without.</summary>
public static class SignInEndpoints
{
    public static void MapSignInEndpoints(this WebApplication app)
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
    }

    private static IResult SignIn(AdminLogin login, AdminSignIn signIn, ILoggerFactory loggerFactory)
    {
        var token = signIn.TrySignIn(login);
        if (token is null)
        {
            LoggerFrom(loggerFactory).LogWarning("Admin sign-in refused: wrong username or password");
            return Results.Unauthorized();
        }
        return Results.Ok(token);
    }

    private static AdminToken SignInAsGuest(AdminSignIn signIn, ILoggerFactory loggerFactory)
    {
        LoggerFrom(loggerFactory).LogInformation("Guest signed in, read only");
        return signIn.SignInAsGuest();
    }

    /// <summary>Every handler here logs under this class's name.</summary>
    private static ILogger LoggerFrom(ILoggerFactory loggerFactory) =>
        loggerFactory.CreateLogger(typeof(SignInEndpoints));
}
