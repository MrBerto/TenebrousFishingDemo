using System.Net.Http.Headers;
using System.Net.Http.Json;
using TenebrousLands.Management.Api.Admin;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace TenebrousLands.Management.Api.Tests;

/// <summary>
/// The real API against a real, throwaway PostgreSQL in Docker, migrated from scratch, so the tests run what
/// production runs. One database per test class.
/// </summary>
public sealed class FishApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUsername = "test-admin";
    public const string AdminPassword = "test-password";
    public const string AdminSiteOrigin = "http://admin-site.test";

    private Task<string>? _editorToken;

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:ManagementDb", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Admin:Username", AdminUsername);
        builder.UseSetting("Admin:PasswordHash", AdminSignIn.HashPassword(AdminPassword));
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(new byte[32]));
        builder.UseSetting("AdminSite:Origins:0", AdminSiteOrigin);
    }

    /// <summary>
    /// Signs in once per factory and reuses the token: sign-in is limited to
    /// <see cref="AdminSignIn.SignInsPerMinute"/> a minute, and the test server's requests all share one address.
    /// </summary>
    public async Task<HttpClient> SignedInClient() =>
        ClientWith(await (_editorToken ??= TokenFrom(client =>
            client.PostAsJsonAsync("/admin/login", new AdminLogin(AdminUsername, AdminPassword)))));

    public async Task<HttpClient> GuestClient() =>
        ClientWith(await TokenFrom(client => client.PostAsync("/admin/guest", null)));

    private async Task<string> TokenFrom(Func<HttpClient, Task<HttpResponseMessage>> signIn)
    {
        var response = await signIn(CreateClient());
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AdminToken>()
            ?? throw new InvalidOperationException("The sign-in answered with no token.");
        return token.Token;
    }

    private HttpClient ClientWith(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
