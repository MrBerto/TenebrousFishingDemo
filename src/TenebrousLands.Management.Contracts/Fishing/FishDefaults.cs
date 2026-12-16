using System;
using System.Collections.Generic;
using System.Linq;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// The default fish, one per <see cref="BaseFish"/>, as they are before anyone edits them: no tint, normal size, no
    /// custom fish. The game ships with this list for when it has no network, and the database is seeded with it, so
    /// both start out the same.
    /// </summary>
    public static class FishDefaults
    {
        /// <summary>A fixed time, so the seed data and the game's built-in list carry the same version.</summary>
        public static readonly DateTime Version = new DateTime(2026, 11, 17, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>A new list of the default fish, one per base fish, in catalog order.</summary>
        public static List<Fish> All() => BaseFishCatalog.All.Select(Unedited).ToList();

        /// <summary>The list the game ships with and the database starts from, at <see cref="Version"/>.</summary>
        public static FishList AsList()
        {
            return new FishList { Version = Version, Fish = All() };
        }

        private static Fish Unedited(BaseFish baseFish)
        {
            return new Fish
            {
                Id = baseFish.Id,
                Name = baseFish.Name,
                BaseId = baseFish.Id,
                IsCustom = false,
                Categories = baseFish.Categories(),
                Tint = FishTint.None,
                MinSize = FishSize.Normal,
                MaxSize = FishSize.Normal,
                UpdatedAt = Version,
            };
        }
    }
}
