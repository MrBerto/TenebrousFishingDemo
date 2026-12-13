using TenebrousLands.Management.Api.Admin;
using TenebrousLands.Management.Api.Database;
using TenebrousLands.Management.Api.Fishing;

if (PasswordHashCommand.TryRun(args))
    return;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.AddManagementDatabase();
builder.AddAdminSignIn();
builder.AddAdminSiteCors();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors(AdminSiteCors.PolicyName);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapSignInEndpoints();
app.MapFishingModule();

await app.MigrateDatabaseIfConfiguredAsync();

app.Run();

/// <summary>Visible to the tests' <c>WebApplicationFactory</c>, in the integration and the endpoint tests.</summary>
public partial class Program;
