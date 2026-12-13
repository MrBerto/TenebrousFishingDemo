using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Api.UnitTests;

/// <summary>
/// What the fish endpoints decide on their own: who may call them, which requests reach the repository, and what the
/// caller is told when the repository has bad news. The integration tests cover the same endpoints against PostgreSQL;
/// these cover what a real database cannot be made to do on cue.
/// </summary>
public sealed class FishEndpointTests : IDisposable
{
    private readonly FakeRepositoryApi _api = new();

    public void Dispose() => _api.Dispose();

    private static NewCustomFish GoldenChub(string name = "Golden Chub") =>
        new() { BaseId = "fish1", Name = name, Tint = "#FFD700", MinSize = FishSize.Normal, MaxSize = FishSize.Normal };

    private async Task<FishEdit> RedEditOf(string id)
    {
        var fish = (await _api.FishRepository.FindAsync(id, CancellationToken.None))!;
        return new FishEdit { Name = fish.Name, Tint = "#FF0000", MinSize = fish.MinSize, MaxSize = fish.MaxSize };
    }

    private async Task<Fish> AddCustomDirectly(string name) =>
        await _api.FishRepository.AddCustomAsync(GoldenChub(name), CancellationToken.None);

    [Fact]
    public async Task A_valid_edit_is_stored_and_answered_with_the_stored_fish()
    {
        var response = await _api.Editor().PutAsJsonAsync("/admin/fish/fish2", await RedEditOf("fish2"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["edit fish2"], _api.FishRepository.Changes);
        var answered = await response.Content.ReadFromJsonAsync<Fish>();
        Assert.Equal("#FF0000", answered!.Tint);
        Assert.Equal(_api.FishRepository.Version, answered.UpdatedAt);
    }

    [Fact]
    public async Task An_edit_that_breaks_the_rules_never_reaches_the_repository()
    {
        var response = await _api.Editor().PutAsJsonAsync("/admin/fish/fish1", new FishEdit { Name = "Chub", Tint = "orange" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.TintField], problem!.Errors.Keys);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task A_name_in_use_whatever_its_case_is_a_name_problem_and_nothing_is_added()
    {
        var response = await _api.Editor().PostAsJsonAsync("/admin/fish", GoldenChub("chub"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([FishEditRules.NameField], problem!.Errors.Keys);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task An_added_fish_is_answered_201_with_its_address()
    {
        var response = await _api.Editor().PostAsJsonAsync("/admin/fish", GoldenChub());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var added = await response.Content.ReadFromJsonAsync<Fish>();
        Assert.Equal($"/admin/fish/{added!.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(["add " + added.Id], _api.FishRepository.Changes);
        Assert.True(added.IsCustom);
    }

    [Fact]
    public async Task A_custom_fish_past_the_limit_is_refused_with_409_and_not_added()
    {
        for (var i = 0; i < FishEditRules.MostCustomFish; i++)
            await AddCustomDirectly($"Custom {i}");
        _api.FishRepository.Changes.Clear();

        var response = await _api.Editor().PostAsJsonAsync("/admin/fish", GoldenChub());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task A_fish_deleted_by_someone_else_during_an_edit_is_404()
    {
        var edit = await RedEditOf("fish2");
        _api.FishRepository.FishVanishesBeforeTheChange = true;

        var response = await _api.Editor().PutAsJsonAsync("/admin/fish/fish2", edit);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task A_fish_deleted_by_someone_else_during_a_delete_is_404()
    {
        var custom = await AddCustomDirectly("Short Lived");
        _api.FishRepository.Changes.Clear();
        _api.FishRepository.FishVanishesBeforeTheChange = true;

        var response = await _api.Editor().DeleteAsync($"/admin/fish/{custom.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task A_default_fish_is_never_handed_to_the_repository_to_delete()
    {
        var response = await _api.Editor().DeleteAsync("/admin/fish/fish1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task A_custom_fish_is_deleted_with_204()
    {
        var custom = await AddCustomDirectly("Doomed Chub");
        _api.FishRepository.Changes.Clear();

        var response = await _api.Editor().DeleteAsync($"/admin/fish/{custom.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(["delete " + custom.Id], _api.FishRepository.Changes);
    }

    [Theory]
    [InlineData("POST", "/admin/fish")]
    [InlineData("PUT", "/admin/fish/fish2")]
    [InlineData("DELETE", "/admin/fish/fish2")]
    public async Task A_guest_is_refused_403_and_changes_nothing(string method, string path)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method != "DELETE")
            request.Content = method == "POST" ? JsonContent.Create(GoldenChub()) : JsonContent.Create(await RedEditOf("fish2"));

        var response = await _api.Guest().SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_api.FishRepository.Changes);
    }

    [Fact]
    public async Task The_admin_list_needs_a_sign_in()
    {
        var response = await _api.Anonymous().GetAsync("/admin/fish");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_failing_database_answers_500_as_a_problem_without_its_details()
    {
        _api.FishRepository.Failure = new InvalidOperationException("Host=secret-db.internal;Password=hunter2");

        var response = await _api.Editor().GetAsync("/admin/fish");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("secret-db", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_game_list_etag_follows_the_repository_version()
    {
        var game = _api.Anonymous();
        var before = (await game.GetAsync("/fish")).Headers.ETag!;

        await _api.FishRepository.EditAsync("fish2", await RedEditOf("fish2"), CancellationToken.None);

        var stale = new HttpRequestMessage(HttpMethod.Get, "/fish");
        stale.Headers.IfNoneMatch.Add(before);
        var afterChange = await game.SendAsync(stale);
        Assert.Equal(HttpStatusCode.OK, afterChange.StatusCode);

        var current = new HttpRequestMessage(HttpMethod.Get, "/fish");
        current.Headers.IfNoneMatch.Add(afterChange.Headers.ETag!);
        Assert.Equal(HttpStatusCode.NotModified, (await game.SendAsync(current)).StatusCode);
    }
}
