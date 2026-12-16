using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// Every species a fish can be based on, with its size limits. Mirrored in the admin site's <c>fish.ts</c>; change
    /// both together.
    /// </summary>
    public static class BaseFishCatalog
    {
        /// <summary>The fish worth 1 food stay close to their model's size.</summary>
        public const float SmallFishSmallest = 0.5f;
        /// <inheritdoc cref="SmallFishSmallest"/>
        public const float SmallFishLargest = 1.5f;

        /// <summary>A carp can grow twice as big as the others.</summary>
        public const float CarpSmallest = 0.5f;
        /// <inheritdoc cref="CarpSmallest"/>
        public const float CarpLargest = 3f;

        private static readonly BaseFish[] _all =
        {
            new BaseFish("fish1", "Chub", FishWater.Freshwater, SmallFishSmallest, SmallFishLargest),
            new BaseFish("fish2", "Rainbow Trout", FishWater.Freshwater, SmallFishSmallest, SmallFishLargest),
            new BaseFish("fish3", "Sea Trout", FishWater.Anadromous, SmallFishSmallest, SmallFishLargest),
            new BaseFish("fish8", "Northern Pike", FishWater.Freshwater, SmallFishSmallest, SmallFishLargest),
            new BaseFish("fish9", "Common Carp", FishWater.Freshwater, CarpSmallest, CarpLargest),
        };

        /// <summary>Every species, in the order the game and the admin site list them.</summary>
        public static IReadOnlyList<BaseFish> All => _all;

        /// <summary>The species with this id, or null when there is none.</summary>
        public static BaseFish Find(string id)
        {
            foreach (var baseFish in _all)
            {
                if (baseFish.Id == id)
                    return baseFish;
            }
            return null;
        }
    }
}
