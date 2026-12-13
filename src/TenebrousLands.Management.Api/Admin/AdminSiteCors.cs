namespace TenebrousLands.Management.Api.Admin;

/// <summary>Lets the admin site, served from another origin, call the API from the browser.</summary>
public static class AdminSiteCors
{
    public const string PolicyName = "admin-site";
    public const string OriginsKey = "AdminSite:Origins";

    public static void AddAdminSiteCors(this WebApplicationBuilder builder)
    {
        var origins = builder.Configuration.GetSection(OriginsKey).Get<string[]>() ?? [];
        builder.Services.AddCors(cors => cors.AddPolicy(PolicyName, policy => policy
            .WithOrigins(origins)
            .WithHeaders("Authorization", "Content-Type", "If-None-Match")
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .WithExposedHeaders("ETag")));
    }
}
