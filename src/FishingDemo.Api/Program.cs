using FishingDemo.Api.Admin;
using FishingDemo.Api.Database;
using FishingDemo.Api.Game;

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
builder.AddFishDatabase();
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
app.MapFishEndpoints();
app.MapAdminEndpoints();

await app.MigrateFishDatabaseIfConfiguredAsync();

app.Run();

/// <summary>Visible to the integration tests' <c>WebApplicationFactory</c>.</summary>
public partial class Program;
