using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Contracts.Tests;

public class FishEditRulesTests
{
    private static Fish Default(string id) => FishDefaults.All().Single(f => f.Id == id);

    private static Fish Chub => Default("fish1");

    private static Fish Carp => Default("fish9");

    private static Fish CustomOn(string baseId) => new()
    {
        Id = "custom-0000abcd",
        Name = "Gold Chub",
        BaseId = baseId,
        IsCustom = true,
        Categories = BaseFishCatalog.Find(baseId)!.Categories(),
    };

    private static FishEdit EditOf(Fish fish) =>
        new() { Name = fish.Name, Tint = fish.Tint, MinSize = fish.MinSize, MaxSize = fish.MaxSize };

    [Fact]
    public void Every_unedited_default_fish_is_acceptable()
    {
        Assert.All(FishDefaults.All(), fish => Assert.True(FishEditRules.IsAcceptable(fish), fish.Id));
    }

    [Theory]
    [InlineData("#FF8800")]
    [InlineData("#ff8800")]
    [InlineData("#000000")]
    public void A_six_digit_hex_tint_is_acceptable(string tint)
    {
        var edit = EditOf(Chub);
        edit.Tint = tint;

        Assert.Empty(FishEditRules.Problems(edit, Chub));
    }

    [Theory]
    [InlineData("")]
    [InlineData("FF8800")]
    [InlineData("#FF880")]
    [InlineData("#FF88000")]
    [InlineData("#GG8800")]
    [InlineData("red")]
    public void Anything_else_is_refused_as_a_tint(string tint)
    {
        var edit = EditOf(Chub);
        edit.Tint = tint;

        Assert.Equal([FishEditRules.TintField], FishEditRules.Problems(edit, Chub).Keys);
    }

    [Fact]
    public void A_missing_tint_is_refused()
    {
        var edit = EditOf(Chub);
        edit.Tint = null!;

        Assert.Contains(FishEditRules.TintField, FishEditRules.Problems(edit, Chub).Keys);
    }

    [Theory]
    [InlineData(0.5f, 0.5f)]
    [InlineData(1.5f, 1.5f)]
    [InlineData(0.75f, 1.25f)]
    public void A_small_fish_may_be_half_to_one_and_a_half_times_normal(float min, float max)
    {
        var edit = EditOf(Chub);
        edit.MinSize = min;
        edit.MaxSize = max;

        Assert.Empty(FishEditRules.Problems(edit, Chub));
    }

    [Theory]
    [InlineData(0.5f, 3f)]
    [InlineData(2f, 2.5f)]
    public void A_carp_may_grow_to_three_times_normal(float min, float max)
    {
        var edit = EditOf(Carp);
        edit.MinSize = min;
        edit.MaxSize = max;

        Assert.Empty(FishEditRules.Problems(edit, Carp));
    }

    [Theory]
    [InlineData("fish1", 0.4f, 1f, FishEditRules.MinSizeField)]
    [InlineData("fish1", 1f, 1.6f, FishEditRules.MaxSizeField)]
    [InlineData("fish8", 1f, 3f, FishEditRules.MaxSizeField)]
    [InlineData("fish9", 1f, 3.1f, FishEditRules.MaxSizeField)]
    [InlineData("fish9", 0.25f, 1f, FishEditRules.MinSizeField)]
    [InlineData("fish1", float.NaN, 1f, FishEditRules.MinSizeField)]
    [InlineData("fish1", 1f, float.PositiveInfinity, FishEditRules.MaxSizeField)]
    public void Sizes_outside_the_base_fish_limits_are_refused(string id, float min, float max, string field)
    {
        var fish = Default(id);
        var edit = EditOf(fish);
        edit.MinSize = min;
        edit.MaxSize = max;

        Assert.Equal([field], FishEditRules.Problems(edit, fish).Keys);
    }

    [Fact]
    public void The_size_problem_names_the_fish_and_its_limits_in_invariant_numbers()
    {
        var edit = EditOf(Chub);
        edit.MaxSize = 2f;

        var message = Assert.Single(FishEditRules.Problems(edit, Chub)[FishEditRules.MaxSizeField]);

        Assert.Equal("A Chub's size must be between 0.5 and 1.5 times the normal size.", message);
    }

    [Fact]
    public void The_smallest_size_cannot_be_larger_than_the_largest()
    {
        var edit = EditOf(Chub);
        edit.MinSize = 1.4f;
        edit.MaxSize = 1f;

        Assert.Equal([FishEditRules.MinSizeField], FishEditRules.Problems(edit, Chub).Keys);
    }

    [Fact]
    public void A_default_fish_keeps_its_name()
    {
        var edit = EditOf(Chub);
        edit.Name = "Gold Chub";

        Assert.Equal([FishEditRules.NameField], FishEditRules.Problems(edit, Chub).Keys);
    }

    [Fact]
    public void A_custom_fish_may_be_renamed()
    {
        var fish = CustomOn("fish1");
        var edit = EditOf(fish);
        edit.Name = "  Silver Chub  ";

        Assert.Empty(FishEditRules.Problems(edit, fish));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("A name that is far too long for any fish to carry")]
    public void A_custom_fish_needs_a_name_of_at_most_forty_characters(string? name)
    {
        var fish = CustomOn("fish1");
        var edit = EditOf(fish);
        edit.Name = name!;

        Assert.Equal([FishEditRules.NameField], FishEditRules.Problems(edit, fish).Keys);
    }

    [Fact]
    public void A_new_custom_fish_within_its_base_limits_is_acceptable()
    {
        var newFish = new NewCustomFish { BaseId = "fish9", Name = "Giant Carp", Tint = "#C08040", MinSize = 2f, MaxSize = 3f };

        Assert.Empty(FishEditRules.Problems(newFish));
    }

    [Fact]
    public void A_new_custom_fish_cannot_borrow_the_carp_limits()
    {
        var newFish = new NewCustomFish { BaseId = "fish1", Name = "Giant Chub", MinSize = 2f, MaxSize = 3f };

        Assert.Equal(
            [FishEditRules.MaxSizeField, FishEditRules.MinSizeField],
            FishEditRules.Problems(newFish).Keys.Order());
    }

    [Fact]
    public void A_new_custom_fish_needs_a_known_base_fish()
    {
        var newFish = new NewCustomFish { BaseId = "fish4", Name = "Mystery" };

        Assert.Equal([FishEditRules.BaseIdField], FishEditRules.Problems(newFish).Keys);
    }

    [Fact]
    public void A_loaded_fish_on_an_unknown_base_is_not_acceptable()
    {
        var fish = CustomOn("fish1");
        fish.BaseId = "fish4";

        Assert.False(FishEditRules.IsAcceptable(fish));
    }
}
