namespace TenebrousLands.Management.Api.Admin;

/// <summary>Who a bearer token belongs to: a claim in the signed token, checked by every admin endpoint.</summary>
/// <remarks>See docs/design-decisions.md, "Roles live in the signed token".</remarks>
public static class AdminRoles
{
    /// <summary>The JWT claim that carries the role.</summary>
    public const string ClaimType = "role";

    /// <summary>Signed in with the admin password: may read and change everything.</summary>
    public const string Editor = "editor";

    /// <summary>
    /// No password: may read, never change. Sees only what is public anyway, such as <c>GET /fish</c>; anything that must
    /// stay private never goes behind this role.
    /// </summary>
    public const string Guest = "guest";

    /// <summary>Endpoints that read, in any module: editors and guests.</summary>
    public const string ReadPolicy = "read";

    /// <summary>Endpoints that change anything, in any module: editors only.</summary>
    public const string EditPolicy = "edit";
}
