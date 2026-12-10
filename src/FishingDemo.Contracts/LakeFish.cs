using System;

namespace FishingDemo.Contracts
{
    /// <summary>One lake fish as the game reads it from <c>GET /fish</c>.</summary>
    public sealed class LakeFish
    {
        /// <summary>The game's species id, <c>fish1</c>..<c>fish9</c>.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Display name. The admin site shows it but cannot change it.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary><c>#RRGGBB</c> multiplied onto the fish's texture. See <see cref="FishTint"/>.</summary>
        public string Tint { get; set; } = FishTint.None;

        /// <summary>Smallest scale a caught fish can roll, relative to the model's normal size.</summary>
        public float MinSize { get; set; } = FishSize.Normal;

        /// <summary>Largest scale a caught fish can roll, relative to the model's normal size.</summary>
        public float MaxSize { get; set; } = FishSize.Normal;

        /// <summary>When this fish was last edited, UTC.</summary>
        public DateTime UpdatedAt { get; set; }
    }
}
