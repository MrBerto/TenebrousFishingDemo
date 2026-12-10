using System.Net.Http.Headers;
using System.Net.Http.Json;
using FishingDemo.Api.Admin;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace FishingDemo.Api.Tests;

/// <summary>
/// The real API against a real, throwaway PostgreSQL in Docker, migrated from scratch, so the tests run what
/// production runs. One database per test class.
/// </summary>
public sealed class FishApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUsername = "test-admin";
    public const string AdminPassword = "test-password";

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
        builder.UseSetting("ConnectionStrings:FishDb", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Admin:Username", AdminUsername);
        builder.UseSetting("Admin:PasswordHash", AdminSignIn.HashPassword(AdminPassword));
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(new byte[32]));
    }

    public async Task<HttpClient> SignedInClient()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/admin/login", new AdminLogin(AdminUsername, AdminPassword));
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<AdminToken>()
            ?? throw new InvalidOperationException("The login answered with no token.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return client;
    }
}
