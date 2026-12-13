using Microsoft.EntityFrameworkCore;
using TenebrousLands.Management.Data;

namespace TenebrousLands.Management.Api.Database;

/// <summary>Connects the API to the shared <see cref="ManagementDb"/>, and migrates it on start when told to.</summary>
public static class DatabaseSetup
{
    public const string ConnectionStringName = "ManagementDb";

    /// <summary>
    /// When true, the API applies pending migrations as it starts. Fine for one replica; with several, migrate from the
    /// deploy pipeline instead so two replicas never migrate at once.
    /// </summary>
    public const string MigrateOnStartupKey = "Database:MigrateOnStartup";

    public static void AddManagementDatabase(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException($"The connection string 'ConnectionStrings:{ConnectionStringName}' is not set.");

        builder.Services.AddDbContext<ManagementDb>(options => options.UseNpgsql(connectionString));
        builder.Services.AddHealthChecks().AddDbContextCheck<ManagementDb>();
    }

    public static async Task MigrateDatabaseIfConfiguredAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(MigrateOnStartupKey))
            return;

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementDb>();
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count == 0)
            return;

        app.Logger.LogInformation("Applying {MigrationCount} database migrations: {Migrations}", pending.Count, pending);
        await db.Database.MigrateAsync();
    }
}
