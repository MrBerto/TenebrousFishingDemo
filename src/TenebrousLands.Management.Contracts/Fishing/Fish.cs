using System;
using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>One fish as the game reads it from <c>GET /fish</c>: a default fish or a custom one.</summary>
    public sealed class Fish
    {
        /// <summary>
        /// Stable id. A default fish has its species id (<c>fish1</c>..<c>fish9</c>); a custom fish has one the API made,
        /// such as <c>custom-3f9a1c2e</c>.
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Display name. A default fish keeps its species name; a custom fish has the name the admin gave it.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>The <see cref="BaseFish"/> whose model the game draws and whose size limits apply.</summary>
        public string BaseId { get; set; } = string.Empty;

        /// <summary>False for the default fish of each species, true for one the admin added.</summary>
        public bool IsCustom { get; set; }

        /// <summary>The <see cref="FishCategory"/> values this fish is caught in, from its base fish's water.</summary>
        public List<string> Categories { get; set; } = new List<string>();

        /// <summary><c>#RRGGBB</c> multiplied onto the fish's texture. See <see cref="FishTint"/>.</summary>
        public string Tint { get; set; } = FishTint.None;

        /// <summary>Smallest scale a caught fish can roll, relative to the model's normal size.</summary>
        public float MinSize { get; set; } = FishSize.Normal;

        /// <summary>Largest scale a caught fish can roll, relative to the model's normal size.</summary>
        public float MaxSize { get; set; } = FishSize.Normal;

        /// <summary>When this fish was added or last edited, UTC.</summary>
        public DateTime UpdatedAt { get; set; }
    }
}
