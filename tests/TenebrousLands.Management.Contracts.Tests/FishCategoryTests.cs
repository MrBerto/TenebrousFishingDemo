using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Contracts.Tests;

public class FishCategoryTests
{
    [Fact]
    public void Freshwater_fish_are_caught_in_lakes_and_rivers_only()
    {
        Assert.Equal([FishCategory.LakesAndRivers], FishCategory.For(FishWater.Freshwater));
    }

    [Fact]
    public void Saltwater_fish_are_caught_in_the_sea_only()
    {
        Assert.Equal([FishCategory.Sea], FishCategory.For(FishWater.Saltwater));
    }

    [Fact]
    public void Anadromous_fish_are_caught_in_both()
    {
        Assert.Equal([FishCategory.LakesAndRivers, FishCategory.Sea], FishCategory.For(FishWater.Anadromous));
    }

    [Fact]
    public void Sea_trout_is_the_one_lake_fish_also_in_the_sea()
    {
        var inTheSea = BaseFishCatalog.All.Where(f => f.Categories().Contains(FishCategory.Sea)).Select(f => f.Id);

        Assert.Equal(["fish3"], inTheSea);
    }

    [Fact]
    public void Every_base_fish_is_caught_in_lakes_and_rivers_for_now()
    {
        Assert.All(BaseFishCatalog.All, f => Assert.Contains(FishCategory.LakesAndRivers, f.Categories()));
    }

    [Fact]
    public void Only_the_carp_may_grow_beyond_one_and_a_half_times_normal()
    {
        Assert.All(BaseFishCatalog.All, f =>
        {
            Assert.Equal(0.5f, f.SmallestSize);
            Assert.Equal(f.Id == "fish9" ? 3f : 1.5f, f.LargestSize);
        });
    }
}
