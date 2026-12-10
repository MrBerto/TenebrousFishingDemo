using System;
using System.Collections.Generic;

namespace FishingDemo.Contracts
{
    /// <summary>
    /// The five lake fish as they are before anyone edits them: no tint, normal size. The game ships with this list
    /// for when it has no network, and the database is seeded with it, so both start out the same.
    /// </summary>
    public static class LakeFishDefaults
    {
        /// <summary>A fixed time, so the seed data and the game's built-in list carry the same version.</summary>
        public static readonly DateTime Version = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc);

        public static List<LakeFish> All()
        {
            return new List<LakeFish>
            {
                Unedited("fish1", "Chub"),
                Unedited("fish2", "Rainbow Trout"),
                Unedited("fish3", "Sea Trout"),
                Unedited("fish8", "Northern Pike"),
                Unedited("fish9", "Common Carp"),
            };
        }

        public static FishList AsList()
        {
            return new FishList { Version = Version, Fish = All() };
        }

        private static LakeFish Unedited(string id, string name)
        {
            return new LakeFish
            {
                Id = id,
                Name = name,
                Tint = FishTint.None,
                MinSize = FishSize.Normal,
                MaxSize = FishSize.Normal,
                UpdatedAt = Version,
            };
        }
    }
}
