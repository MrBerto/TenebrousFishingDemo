using TenebrousLands.Management.Contracts.Fishing;

namespace TenebrousLands.Management.Contracts.Tests;

public class FishTintTests
{
    [Fact]
    public void Channels_reads_red_green_and_blue()
    {
        Assert.Equal(((byte)0xFF, (byte)0x88, (byte)0x00), FishTint.Channels("#FF8800"));
    }

    [Fact]
    public void Lower_and_upper_case_tints_normalize_to_the_same_colour()
    {
        Assert.Equal(FishTint.Normalized("#FF8800"), FishTint.Normalized("#ff8800"));
    }

    [Fact]
    public void No_tint_is_white()
    {
        Assert.Equal(((byte)255, (byte)255, (byte)255), FishTint.Channels(FishTint.None));
    }
}
