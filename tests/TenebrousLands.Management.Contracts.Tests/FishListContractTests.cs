using System.Text.Json;
using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Contracts.Tests;

/// <summary>The sample in /contracts is what the game is written against; these keep it and the classes in step.</summary>
public class FishListContractTests
{
    private static readonly JsonSerializerOptions _web = new(JsonSerializerDefaults.Web);

    private static FishList ReadSample()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "contracts", "fish-list.sample.json"));
        return JsonSerializer.Deserialize<FishList>(json, _web)
            ?? throw new InvalidOperationException("The sample fish list deserialized to null.");
    }

    [Fact]
    public void The_sample_lists_the_default_fish_first_then_custom_ones()
    {
        var sample = ReadSample().Fish;
        var defaultIds = FishDefaults.All().Select(f => f.Id);

        Assert.Equal(defaultIds, sample.TakeWhile(f => !f.IsCustom).Select(f => f.Id));
        Assert.All(sample.SkipWhile(f => !f.IsCustom), fish => Assert.True(fish.IsCustom, fish.Id));
        Assert.Contains(sample, f => f.IsCustom);
    }

    [Fact]
    public void Every_fish_in_the_sample_is_acceptable()
    {
        Assert.All(ReadSample().Fish, fish => Assert.True(FishEditRules.IsAcceptable(fish), fish.Id));
    }

    [Fact]
    public void Every_fish_in_the_sample_has_its_base_fish_categories()
    {
        Assert.All(ReadSample().Fish, fish => Assert.Equal(BaseFishCatalog.Find(fish.BaseId)!.Categories(), fish.Categories));
    }

    [Fact]
    public void Every_default_fish_in_the_sample_is_its_own_base()
    {
        Assert.All(ReadSample().Fish.Where(f => !f.IsCustom), fish => Assert.Equal(fish.Id, fish.BaseId));
    }

    [Fact]
    public void The_sample_version_is_utc_and_no_older_than_any_fish()
    {
        var sample = ReadSample();

        Assert.Equal(DateTimeKind.Utc, sample.Version.Kind);
        Assert.All(sample.Fish, fish => Assert.True(fish.UpdatedAt <= sample.Version, fish.Id));
    }

    [Fact]
    public void Default_fish_round_trip_through_json_unchanged()
    {
        var defaults = FishDefaults.AsList();

        var json = JsonSerializer.Serialize(defaults, _web);
        var back = JsonSerializer.Deserialize<FishList>(json, _web)!;

        Assert.Equal(json, JsonSerializer.Serialize(back, _web));
        Assert.Contains("\"minSize\":1", json);
        Assert.Contains("\"baseId\":\"fish1\"", json);
        Assert.Contains("\"isCustom\":false", json);
        Assert.Contains("\"categories\":[\"lakesAndRivers\",\"sea\"]", json);
    }

    [Fact]
    public void Every_default_fish_is_unedited()
    {
        Assert.All(FishDefaults.All(), fish =>
        {
            Assert.Equal(FishTint.None, fish.Tint);
            Assert.Equal(FishSize.Normal, fish.MinSize);
            Assert.Equal(FishSize.Normal, fish.MaxSize);
            Assert.Equal(FishDefaults.Version, fish.UpdatedAt);
            Assert.False(fish.IsCustom);
        });
    }
}
