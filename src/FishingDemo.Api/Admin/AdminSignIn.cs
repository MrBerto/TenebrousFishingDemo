using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FishingDemo.Api.Admin;

public sealed record AdminLogin(string Username, string Password);

public sealed record AdminToken(string Token, DateTime ExpiresAt);

/// <summary>Checks the admin's password and hands out short-lived bearer tokens for the admin endpoints.</summary>
public sealed class AdminSignIn(
    IOptions<AdminAccountSettings> account,
    IOptions<AdminTokenSettings> tokens,
    TimeProvider clock)
{
    public const string LoginRateLimitPolicy = "admin-login";

    private static readonly PasswordHasher<AdminAccountSettings> _hasher = new();

    public AdminToken? TrySignIn(AdminLogin login)
    {
        var settings = account.Value;
        bool usernameMatches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(login.Username ?? string.Empty),
            Encoding.UTF8.GetBytes(settings.Username));
        bool passwordMatches = _hasher.VerifyHashedPassword(settings, settings.PasswordHash, login.Password ?? string.Empty)
            != PasswordVerificationResult.Failed;

        return usernameMatches && passwordMatches ? IssueToken(settings.Username) : null;
    }

    public static string HashPassword(string password) => _hasher.HashPassword(new AdminAccountSettings(), password);

    public static SymmetricSecurityKey SigningKey(AdminTokenSettings settings) =>
        new(Convert.FromBase64String(settings.SigningKey));

    private AdminToken IssueToken(string username)
    {
        var settings = tokens.Value;
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddHours(settings.LifetimeHours);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Issuer,
            Subject = new ClaimsIdentity([new Claim(ClaimTypes.Name, username)]),
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(SigningKey(settings), SecurityAlgorithms.HmacSha256),
        });
        return new AdminToken(token, expires);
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
                };
            });
        builder.Services.AddAuthorization();

        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(AdminSignIn.LoginRateLimitPolicy, http => RateLimitPartition.GetFixedWindowLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
        });
    }
}
