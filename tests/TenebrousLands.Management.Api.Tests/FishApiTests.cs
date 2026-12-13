using System.Net;
using System.Net.Http.Json;
using TenebrousLands.Management.Api.Admin;
using TenebrousLands.Management.Contracts.Fishing;
using Microsoft.AspNetCore.Mvc;

namespace TenebrousLands.Management.Api.Tests;

/// <summary>The tests share one database, so each custom fish gets a name no other test uses.</summary>
public class FishApiTests(FishApiFactory api) : IClassFixture<FishApiFactory>
{
    private static string UniqueName(string name) => $"{name} {Guid.NewGuid().ToString("N")[..6]}";

    private async Task<FishList> GameList() => (await api.CreateClient().GetFromJsonAsync<FishList>("/fish"))!;

    private static FishEdit EditOf(Fish fish) =>
        new() { Name = fish.Name, Tint = fish.Tint, MinSize = fish.MinSize, MaxSize = fish.MaxSize };

    [Fact]
    public async Task The_game_gets_the_default_fish_first_with_their_base_and_categories()
    {
        var list = await GameList();

        var defaults = list.Fish.Where(f => !f.IsCustom).ToList();
        Assert.Equal(FishDefaults.All().Select(f => f.Id), defaults.Select(f => f.Id));
        Assert.All(defaults, fish => Assert.Equal(fish.Id, fish.BaseId));
        Assert.Equal([FishCategory.LakesAndRivers, FishCategory.Sea], defaults.Single(f => f.Id == "fish3").Categories);
        Assert.Equal([FishCategory.LakesAndRivers], defaults.Single(f => f.Id == "fish9").Categories);
    }

    [Fact]
    public async Task An_unchanged_list_answers_304_to_its_own_etag()
    {
        var client = api.CreateClient();
        var first = await client.GetAsync("/fish");
        var etag = first.Headers.ETag;
        Assert.NotNull(etag);

        var request = new HttpRequestMessage(HttpMethod.Get, "/fish");
        request.Headers.IfNoneMatch.Add(etag);
        var second = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
    }

    [Fact]
    public async Task Editing_a_fish_needs_the_admin_to_sign_in()
    {
        var response = await api.CreateClient().PutAsJsonAsync("/admin/fish/fish2", new FishEdit { Tint = "#FF0000" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_admin_signs_in_as_an_editor()
    {
        var response = await api.CreateClient().PostAsJsonAsync(
            "/admin/login", new AdminLogin(FishApiFactory.AdminUsername, FishApiFactory.AdminPassword));

        var token = await response.Content.ReadFromJsonAsync<AdminToken>();
        Assert.Equal(AdminRoles.Editor, token!.Role);
    }

    [Fact]
    public async Task A_guest_can_read_the_admin_fish_list()
    {
        var guest = await api.GuestClient();

        var list = await guest.GetFromJsonAsync<FishList>("/admin/fish");

        Assert.Equal(FishDefaults.All().Select(f => f.Id), list!.Fish.Where(f => !f.IsCustom).Select(f => f.Id));
    }

    [Fact]
    public async Task A_guest_cannot_edit_a_fish()
    {
        var guest = await api.GuestClient();

        var response = await guest.PutAsJsonAsync("/admin/fish/fish2", new FishEdit { Name = "Rainbow Trout", Tint = "#FF0000" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotEqual("#FF0000", (await GameList()).Fish.Single(f => f.Id == "fish2").Tint);
    }

    [Fact]
    public async Task A_guest_cannot_add_a_custom_fish()
    {
        var guest = await api.GuestClient();
        var name = UniqueName("Guest Chub");

        var response = await guest.PostAsJsonAsync("/admin/fish", new NewCustomFish { BaseId = "fish1", Name = name });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain((await GameList()).Fish, f => f.Name == name);
    }

    [Fact]
    public async Task A_guest_cannot_delete_a_custom_fish()
    {
        var admin = await api.SignedInClient();
        var added = await AddCustom(admin, new NewCustomFish { BaseId = "fish1", Name = UniqueName("Kept Chub") });
        var guest = await api.GuestClient();

        var response = await guest.DeleteAsync($"/admin/fish/{added.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains((await GameList()).Fish, f => f.Id == added.Id);
    }

    [Fact]
    public async Task A_wrong_password_is_refused()
    {
        var response = await api.CreateClient().PostAsJsonAsync(
            "/admin/login", new AdminLogin(FishApiFactory.AdminUsername, "not-the-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_edit_reaches_the_game_with_a_new_version()
    {
        var admin = await api.SignedInClient();
        var before = await GameList();

        var edit = await admin.PutAsJsonAsync(
            "/admin/fish/fish8", new FishEdit { Name = "Northern Pike", Tint = "#ff8800", MinSize = 0.8f, MaxSize = 1.4f });
        edit.EnsureSuccessStatusCode();

        var after = await GameList();
        var pike = after.Fish.Single(f => f.Id == "fish8");
        Assert.Equal("#FF8800", pike.Tint);
        Assert.Equal(0.8f, pike.MinSize);
        Assert.Equal(1.4f, pike.MaxSize);
        Assert.True(after.Version > before.Version);
        Assert.Equal(after.Version, pike.UpdatedAt);
    }

    [Fact]
    public async Task A_bad_edit_is_refused_with_the_field_that_broke_the_rules()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish1", new FishEdit { Name = "Chub", Tint = "orange" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.TintField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task A_small_fish_cannot_be_given_the_carp_size()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish1", new FishEdit { Name = "Chub", MinSize = 1f, MaxSize = 3f });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.MaxSizeField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task A_default_fish_cannot_be_renamed()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish2", new FishEdit { Name = "Golden Trout" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.NameField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task Editing_a_fish_that_does_not_exist_is_404()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish4", new FishEdit { Name = "Mystery" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_custom_fish_reaches_the_game_with_a_new_version()
    {
        var admin = await api.SignedInClient();
        var before = await GameList();
        var name = UniqueName("Golden Carp");

        var added = await AddCustom(
            admin, new NewCustomFish { BaseId = "fish9", Name = $"  {name} ", Tint = "#ffc040", MinSize = 2f, MaxSize = 3f });

        var after = await GameList();
        var golden = after.Fish.Single(f => f.Id == added.Id);
        Assert.StartsWith("custom-", golden.Id);
        Assert.Equal(name, golden.Name);
        Assert.Equal("fish9", golden.BaseId);
        Assert.True(golden.IsCustom);
        Assert.Equal([FishCategory.LakesAndRivers], golden.Categories);
        Assert.Equal("#FFC040", golden.Tint);
        Assert.Equal((2f, 3f), (golden.MinSize, golden.MaxSize));
        Assert.True(after.Version > before.Version);
    }

    [Fact]
    public async Task A_custom_fish_must_stay_within_its_base_fish_limits()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PostAsJsonAsync(
            "/admin/fish", new NewCustomFish { BaseId = "fish2", Name = UniqueName("Huge Trout"), MinSize = 1f, MaxSize = 2f });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.MaxSizeField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task A_custom_fish_needs_a_known_base_fish()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PostAsJsonAsync("/admin/fish", new NewCustomFish { BaseId = "fish4", Name = UniqueName("Mystery") });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.BaseIdField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task Two_fish_cannot_share_a_name_whatever_its_case()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PostAsJsonAsync("/admin/fish", new NewCustomFish { BaseId = "fish1", Name = "common CARP" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.NameField], problem!.Errors.Keys);
    }

    [Fact]
    public async Task A_custom_fish_can_be_renamed_and_resized()
    {
        var admin = await api.SignedInClient();
        var added = await AddCustom(admin, new NewCustomFish { BaseId = "fish2", Name = UniqueName("Pale Trout") });
        var newName = UniqueName("Dark Trout");

        var response = await admin.PutAsJsonAsync(
            $"/admin/fish/{added.Id}", new FishEdit { Name = newName, Tint = "#203040", MinSize = 0.5f, MaxSize = 1.5f });

        response.EnsureSuccessStatusCode();
        var edited = (await GameList()).Fish.Single(f => f.Id == added.Id);
        Assert.Equal((newName, "#203040", 0.5f, 1.5f), (edited.Name, edited.Tint, edited.MinSize, edited.MaxSize));
    }

    [Fact]
    public async Task Deleting_the_newest_fish_still_moves_the_version_forward()
    {
        var admin = await api.SignedInClient();
        var added = await AddCustom(admin, new NewCustomFish { BaseId = "fish1", Name = UniqueName("Brief Chub") });
        var withIt = await GameList();

        var response = await admin.DeleteAsync($"/admin/fish/{added.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var withoutIt = await GameList();
        Assert.DoesNotContain(withoutIt.Fish, f => f.Id == added.Id);
        Assert.True(withoutIt.Version > withIt.Version);
    }

    [Fact]
    public async Task A_default_fish_cannot_be_deleted()
    {
        var admin = await api.SignedInClient();

        var response = await admin.DeleteAsync("/admin/fish/fish1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains((await GameList()).Fish, f => f.Id == "fish1");
    }

    [Fact]
    public async Task Deleting_a_fish_that_does_not_exist_is_404()
    {
        var admin = await api.SignedInClient();

        var response = await admin.DeleteAsync("/admin/fish/custom-00000000");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task The_admin_site_may_change_fish_from_the_browser(string method)
    {
        var preflight = new HttpRequestMessage(HttpMethod.Options, "/admin/fish/custom-00000000");
        preflight.Headers.Add("Origin", FishApiFactory.AdminSiteOrigin);
        preflight.Headers.Add("Access-Control-Request-Method", method);

        var response = await api.CreateClient().SendAsync(preflight);

        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Methods", out var allowed), "no CORS answer");
        Assert.Contains(method, string.Join(",", allowed));
    }

    [Fact]
    public async Task Health_reports_the_database_reachable()
    {
        var response = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    internal static async Task<Fish> AddCustom(HttpClient admin, NewCustomFish newFish)
    {
        var response = await admin.PostAsJsonAsync("/admin/fish", newFish);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Fish>())!;
    }
}
