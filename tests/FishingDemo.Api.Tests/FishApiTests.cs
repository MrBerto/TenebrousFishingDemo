using System.Net;
using System.Net.Http.Json;
using FishingDemo.Api.Admin;
using FishingDemo.Contracts;
using Microsoft.AspNetCore.Mvc;

namespace FishingDemo.Api.Tests;

public class FishApiTests(FishApiFactory api) : IClassFixture<FishApiFactory>
{
    [Fact]
    public async Task The_game_gets_the_five_lake_fish_from_a_fresh_database()
    {
        var list = await api.CreateClient().GetFromJsonAsync<FishList>("/fish");

        Assert.NotNull(list);
        Assert.Equal(LakeFishDefaults.All().Select(f => f.Id), list.Fish.Select(f => f.Id));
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

        Assert.Equal(LakeFishDefaults.All().Select(f => f.Id), list!.Fish.Select(f => f.Id));
    }

    [Fact]
    public async Task A_guest_cannot_edit_a_fish()
    {
        var guest = await api.GuestClient();

        var response = await guest.PutAsJsonAsync("/admin/fish/fish2", new FishEdit { Tint = "#FF0000" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var fish = (await api.CreateClient().GetFromJsonAsync<FishList>("/fish"))!.Fish.Single(f => f.Id == "fish2");
        Assert.NotEqual("#FF0000", fish.Tint);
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
        var before = await admin.GetFromJsonAsync<FishList>("/fish");

        var edit = await admin.PutAsJsonAsync("/admin/fish/fish8", new FishEdit { Tint = "#ff8800", MinSize = 1.5f, MaxSize = 2f });
        edit.EnsureSuccessStatusCode();

        var after = await api.CreateClient().GetFromJsonAsync<FishList>("/fish");
        var pike = after!.Fish.Single(f => f.Id == "fish8");
        Assert.Equal("#FF8800", pike.Tint);
        Assert.Equal(1.5f, pike.MinSize);
        Assert.Equal(2f, pike.MaxSize);
        Assert.True(after.Version > before!.Version);
    }

    [Fact]
    public async Task A_bad_edit_is_refused_with_the_field_that_broke_the_rules()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish1", new FishEdit { Tint = "orange" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(FishEditRules.TintField, problem!.Errors.Keys);
    }

    [Fact]
    public async Task Editing_a_fish_that_does_not_exist_is_404()
    {
        var admin = await api.SignedInClient();

        var response = await admin.PutAsJsonAsync("/admin/fish/fish4", new FishEdit());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Health_reports_the_database_reachable()
    {
        var response = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
