using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TenebrousLands.Management.Api.Admin;

public sealed record AdminLogin(string Username, string Password);

/// <summary>A bearer token and the role inside it, so the site can show what the signed-in user may do.</summary>
public sealed record AdminToken(string Token, DateTime ExpiresAt, string Role);

/// <summary>
/// Checks the admin's password and hands out short-lived bearer tokens for the admin endpoints: an editor token for the
/// admin, a read-only guest token for anyone who asks.
/// </summary>
public sealed class AdminSignIn(
    IOptions<AdminAccountSettings> account,
    IOptions<AdminTokenSettings> tokens,
    TimeProvider clock)
{
    public const string LoginRateLimitPolicy = "admin-login";
    public const string GuestRateLimitPolicy = "guest-login";
    public const int SignInsPerMinute = 5;
    public const int GuestVisitsPerMinute = 30;
    public const string GuestName = "guest";

    private static readonly PasswordHasher<AdminAccountSettings> _hasher = new();

    public AdminToken? TrySignIn(AdminLogin login)
    {
        var settings = account.Value;
        bool usernameMatches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(login.Username ?? string.Empty),
            Encoding.UTF8.GetBytes(settings.Username));
        bool passwordMatches = _hasher.VerifyHashedPassword(settings, settings.PasswordHash, login.Password ?? string.Empty)
            != PasswordVerificationResult.Failed;

        return usernameMatches && passwordMatches ? IssueToken(settings.Username, AdminRoles.Editor) : null;
    }

    /// <summary>No password: the token can read what the public endpoints already show, and change nothing.</summary>
    public AdminToken SignInAsGuest() => IssueToken(GuestName, AdminRoles.Guest);

    public static string HashPassword(string password) => _hasher.HashPassword(new AdminAccountSettings(), password);

    public static SymmetricSecurityKey SigningKey(AdminTokenSettings settings) =>
        new(Convert.FromBase64String(settings.SigningKey));

    private AdminToken IssueToken(string username, string role)
    {
        var settings = tokens.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddHours(settings.LifetimeHours);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Issuer,
            Subject = new ClaimsIdentity([new Claim(ClaimTypes.Name, username), new Claim(AdminRoles.ClaimType, role)]),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256),
        });
        return new AdminToken(token, expires, role);
    }
}

public static class AdminSignInSetup
{
    public static void AddAdminSignIn(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<AdminAccountSettings>()
            .Bind(builder.Configuration.GetSection(AdminAccountSettings.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddOptions<AdminTokenSettings>()
            .Bind(builder.Configuration.GetSection(AdminTokenSettings.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddSingleton<AdminSignIn>();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AdminTokenSettings>>((bearer, tokens) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = tokens.Value.Issuer,
                    ValidAudience = tokens.Value.Issuer,
                    IssuerSigningKey = AdminSignIn.SigningKey(tokens.Value),
                    RoleClaimType = AdminRoles.ClaimType,
                };
            });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AdminRoles.ReadPolicy, policy => policy.RequireRole(AdminRoles.Editor, AdminRoles.Guest))
            .AddPolicy(AdminRoles.EditPolicy, policy => policy.RequireRole(AdminRoles.Editor));

        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = (rejected, _) =>
            {
                var http = rejected.HttpContext;
                var log = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AdminSignInSetup));
                log.LogWarning(
                    "Rate limit refused {Method} {Path} from {Address}",
                    http.Request.Method, http.Request.Path, ClientAddress(http));
                return ValueTask.CompletedTask;
            };
            limiter.AddPolicy(AdminSignIn.LoginRateLimitPolicy, PerAddress(AdminSignIn.SignInsPerMinute));
            limiter.AddPolicy(AdminSignIn.GuestRateLimitPolicy, PerAddress(AdminSignIn.GuestVisitsPerMinute));
        });
    }

    /// <summary>
    /// A fixed window of a minute per client address. Behind a proxy such as Azure Container Apps' ingress, set
    /// <c>ASPNETCORE_FORWARDEDHEADERS_ENABLED=true</c>, or every visitor shares the proxy's address and one window.
    /// </summary>
    private static Func<HttpContext, RateLimitPartition<string>> PerAddress(int permitLimit) =>
        http => RateLimitPartition.GetFixedWindowLimiter(
            ClientAddress(http),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1) });

    /// <summary>The test server has no remote address, so its requests share one window.</summary>
    private static string ClientAddress(HttpContext http) => http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
