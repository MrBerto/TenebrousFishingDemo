using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TenebrousLands.Management.Data.Fishing;

namespace TenebrousLands.Management.Data;

/// <summary>
/// What a host needs from the Data project: the database and each module's repository, and the migrations. The host
/// reads the settings; everything that touches the database stays here.
/// </summary>
public static class ManagementDataSetup
{
    /// <summary>Registers <see cref="ManagementDb"/> and every module's repository, one per request.</summary>
    public static IServiceCollection AddManagementData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ManagementDb>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IFishRepository, FishRepository>();
        return services;
    }

    /// <summary>Applies the migrations the database has not had yet, and logs which.</summary>
    public static async Task MigrateManagementDbAsync(this IServiceProvider serviceProvider, ILogger log, CancellationToken cancel)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ManagementDb>();
        var pending = (await db.Database.GetPendingMigrationsAsync(cancel)).ToList();
        if (pending.Count == 0)
            return;

        log.LogInformation("Applying {MigrationCount} database migrations: {Migrations}", pending.Count, pending);
        await db.Database.MigrateAsync(cancel);
    }
}
