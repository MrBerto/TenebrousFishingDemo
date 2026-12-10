using FishingDemo.Contracts;

namespace FishingDemo.Contracts.Tests;

public class FishEditRulesTests
{
    [Fact]
    public void An_unedited_fish_is_acceptable()
    {
        Assert.Empty(FishEditRules.Problems(new FishEdit()));
    }

    [Theory]
    [InlineData("#FF8800")]
    [InlineData("#ff8800")]
    [InlineData("#000000")]
    public void A_six_digit_hex_tint_is_acceptable(string tint)
    {
        Assert.Empty(FishEditRules.Problems(new FishEdit { Tint = tint }));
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
        var problems = FishEditRules.Problems(new FishEdit { Tint = tint });

        Assert.Equal([FishEditRules.TintField], problems.Keys);
    }

    [Fact]
    public void A_missing_tint_is_refused()
    {
        var problems = FishEditRules.Problems(new FishEdit { Tint = null! });

        Assert.Contains(FishEditRules.TintField, problems.Keys);
    }

    [Theory]
    [InlineData(0.25f, 0.25f)]
    [InlineData(4f, 4f)]
    [InlineData(0.5f, 2f)]
    public void Sizes_within_a_quarter_and_four_times_normal_are_acceptable(float min, float max)
    {
        Assert.Empty(FishEditRules.Problems(new FishEdit { MinSize = min, MaxSize = max }));
    }

    [Theory]
    [InlineData(0.2f, 1f, FishEditRules.MinSizeField)]
    [InlineData(1f, 4.5f, FishEditRules.MaxSizeField)]
    [InlineData(float.NaN, 1f, FishEditRules.MinSizeField)]
    [InlineData(1f, float.PositiveInfinity, FishEditRules.MaxSizeField)]
    public void Sizes_outside_the_bounds_are_refused(float min, float max, string field)
    {
        var problems = FishEditRules.Problems(new FishEdit { MinSize = min, MaxSize = max });

        Assert.Equal([field], problems.Keys);
    }

    [Fact]
    public void The_smallest_size_cannot_be_larger_than_the_largest()
    {
        var problems = FishEditRules.Problems(new FishEdit { MinSize = 2f, MaxSize = 1f });

        Assert.Equal([FishEditRules.MinSizeField], problems.Keys);
    }
}
