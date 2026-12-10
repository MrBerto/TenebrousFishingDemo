using System.Text.Json;
using FishingDemo.Contracts;

namespace FishingDemo.Contracts.Tests;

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
    public void The_sample_lists_exactly_the_default_lake_fish()
    {
        var sampleIds = ReadSample().Fish.Select(f => f.Id);
        var defaultIds = LakeFishDefaults.All().Select(f => f.Id);

        Assert.Equal(defaultIds, sampleIds);
    }

    [Fact]
    public void Every_fish_in_the_sample_is_acceptable()
    {
        Assert.All(ReadSample().Fish, fish => Assert.True(FishEditRules.IsAcceptable(fish), fish.Id));
    }

    [Fact]
    public void The_sample_version_is_utc()
    {
        Assert.Equal(DateTimeKind.Utc, ReadSample().Version.Kind);
    }

    [Fact]
    public void Default_fish_round_trip_through_json_unchanged()
    {
        var defaults = LakeFishDefaults.AsList();

        var json = JsonSerializer.Serialize(defaults, _web);
        var back = JsonSerializer.Deserialize<FishList>(json, _web)!;

        Assert.Equal(json, JsonSerializer.Serialize(back, _web));
        Assert.Contains("\"minSize\":1", json);
    }

    [Fact]
    public void Every_default_fish_is_unedited()
    {
        Assert.All(LakeFishDefaults.All(), fish =>
        {
            Assert.Equal(FishTint.None, fish.Tint);
            Assert.Equal(FishSize.Normal, fish.MinSize);
            Assert.Equal(FishSize.Normal, fish.MaxSize);
            Assert.Equal(LakeFishDefaults.Version, fish.UpdatedAt);
        });
    }
}
