using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TenebrousLands.Management.Api.Admin;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Api.UnitTests;

/// <summary>
/// The real API, with its routing, sign-in, roles and error handling, but with <see cref="FakeFishRepository"/> in
/// place of the database. The connection string points nowhere: nothing may reach for the database. Make one per
/// test, so each test starts from the default fish.
/// </summary>
public sealed class FakeRepositoryApi : WebApplicationFactory<Program>
{
    private const string AdminUsername = "test-admin";
    private const string AdminPassword = "test-password";

    /// <summary>Hashing is slow on purpose, so it is done once for every test.</summary>
    private static readonly string _passwordHash = AdminSignIn.HashPassword(AdminPassword);

    public FakeFishRepository FishRepository { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:ManagementDb", "Host=database-not-used.invalid");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Admin:Username", AdminUsername);
        builder.UseSetting("Admin:PasswordHash", _passwordHash);
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(new byte[32]));
        builder.ConfigureTestServices(services => services.AddSingleton<IFishRepository>(FishRepository));
    }

    public HttpClient Anonymous() => CreateClient();

    /// <summary>Signs in through <see cref="AdminSignIn"/> itself, so the sign-in rate limit never gets in the way.</summary>
    public HttpClient Editor()
    {
        var token = Services.GetRequiredService<AdminSignIn>().TrySignIn(new AdminLogin(AdminUsername, AdminPassword))
            ?? throw new InvalidOperationException("The test admin's password was refused.");
        return ClientWith(token);
    }

    public HttpClient Guest() => ClientWith(Services.GetRequiredService<AdminSignIn>().SignInAsGuest());

    private HttpClient ClientWith(AdminToken token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return client;
    }
}
