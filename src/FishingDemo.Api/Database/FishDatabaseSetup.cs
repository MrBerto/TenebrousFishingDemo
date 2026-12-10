using Microsoft.EntityFrameworkCore;

namespace FishingDemo.Api.Database;

public static class FishDatabaseSetup
{
    public const string ConnectionStringName = "FishDb";

    /// <summary>
    /// When true, the API applies pending migrations as it starts. Fine for one replica; with several, migrate from the
    /// deploy pipeline instead so two replicas never migrate at once.
    /// </summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    public static void AddFishDatabase(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"The connection string 'ConnectionStrings:{ConnectionStringName}' is not set.");

        builder.Services.AddDbContext<FishDb>(options => options.UseNpgsql(connectionString));
        builder.Services.AddHealthChecks().AddDbContextCheck<FishDb>();
    }

    public static async Task MigrateFishDatabaseIfConfiguredAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(MigrateOnStartupKey))
            return;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FishDb>();
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
            return;

        app.Logger.LogInformation("Applying {MigrationCount} database migrations: {Migrations}", pending.Count, pending);
        await db.Database.MigrateAsync();
    }
}
