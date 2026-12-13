using System.Net;
using System.Net.Http.Json;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Api.Tests;

/// <summary>Fills the list with custom fish, so it has a database of its own.</summary>
public class CustomFishLimitTests(FishApiFactory api) : IClassFixture<FishApiFactory>
{
    [Fact]
    public async Task No_more_custom_fish_than_the_limit_can_be_added()
    {
        var admin = await api.SignedInClient();
        for (var number = 1; number <= FishEditRules.MostCustomFish; number++)
            await FishApiTests.AddCustom(admin, new NewCustomFish { BaseId = "fish1", Name = $"Chub {number}" });

        var refused = await admin.PostAsJsonAsync("/admin/fish", new NewCustomFish { BaseId = "fish1", Name = "One Chub Too Many" });

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
    }
}
