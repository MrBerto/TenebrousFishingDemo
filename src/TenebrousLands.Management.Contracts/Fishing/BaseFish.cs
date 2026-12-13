using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// A species the game has a model for. Every fish in the list, default or custom, is drawn with one of these
    /// models and must keep its size within the species' limits.
    /// </summary>
    public sealed class BaseFish
    {
        public BaseFish(string id, string name, FishWater water, float smallestSize, float largestSize)
        {
            Id = id;
            Name = name;
            Water = water;
            SmallestSize = smallestSize;
            LargestSize = largestSize;
        }

        /// <summary>The game's species id, <c>fish1</c>..<c>fish9</c>; also the name of its picture on the admin site.</summary>
        public string Id { get; }

        public string Name { get; }

        public FishWater Water { get; }

        /// <summary>The smallest scale on the model's normal size that a fish of this species may have.</summary>
        public float SmallestSize { get; }

        /// <summary>The largest scale on the model's normal size that a fish of this species may have.</summary>
        public float LargestSize { get; }

        public List<string> Categories() => FishCategory.For(Water);
    }
}
