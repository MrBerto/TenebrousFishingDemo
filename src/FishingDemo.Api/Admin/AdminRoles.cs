namespace FishingDemo.Api.Admin;

/// <summary>
/// Who a bearer token belongs to. The role is a claim inside the signed token, so the site cannot change it, and every
/// admin endpoint checks it: hiding a button on the site is only a courtesy.
/// </summary>
public static class AdminRoles
{
    /// <summary>The JWT claim that carries the role.</summary>
    public const string ClaimType = "role";

    /// <summary>Signed in with the admin password: may read and edit fish.</summary>
    public const string Editor = "editor";

    /// <summary>No password: may read the fish list, never change it. Sees only what <c>GET /fish</c> already shows.</summary>
    public const string Guest = "guest";

    /// <summary>Endpoints that read the fish list: editors and guests.</summary>
    public const string ReadFishPolicy = "read-fish";

    /// <summary>Endpoints that change a fish: editors only.</summary>
    public const string EditFishPolicy = "edit-fish";
}
