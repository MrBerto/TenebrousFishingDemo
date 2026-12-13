using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// The kinds of fishing spot, as written in <see cref="Fish.Categories"/>. The lake scene shows
    /// <see cref="LakesAndRivers"/>; <see cref="Sea"/> is in the data so a sea scene needs no new contract.
    /// </summary>
    public static class FishCategory
    {
        /// <summary>Freshwater and anadromous fish.</summary>
        public const string LakesAndRivers = "lakesAndRivers";

        /// <summary>Saltwater and anadromous fish.</summary>
        public const string Sea = "sea";

        /// <summary>Every category a fish of this water is caught in, in a fixed order.</summary>
        public static List<string> For(FishWater water)
        {
            var categories = new List<string>();
            if (water == FishWater.Freshwater || water == FishWater.Anadromous)
                categories.Add(LakesAndRivers);
            if (water == FishWater.Saltwater || water == FishWater.Anadromous)
                categories.Add(Sea);
            return categories;
        }
    }
}
