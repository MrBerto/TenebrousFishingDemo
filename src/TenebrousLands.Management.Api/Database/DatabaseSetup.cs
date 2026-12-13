using TenebrousLands.Management.Data;

namespace TenebrousLands.Management.Api.Database;

/// <summary>
/// Reads the database settings and hands them to the Data project, which registers <see cref="ManagementDb"/> and the
/// repositories and owns the migrations.
/// </summary>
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

        builder.Services.AddManagementData(connectionString);
        builder.Services.AddHealthChecks().AddDbContextCheck<ManagementDb>();
    }

    public static async Task MigrateDatabaseIfConfiguredAsync(this WebApplication app)
    {
        if (app.Configuration.GetValue<bool>(MigrateOnStartupKey))
            await app.Services.MigrateManagementDbAsync(app.Logger, app.Lifetime.ApplicationStopping);
    }
}
