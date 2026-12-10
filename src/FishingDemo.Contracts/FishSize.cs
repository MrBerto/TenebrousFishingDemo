namespace FishingDemo.Contracts
{
    /// <summary>
    /// A fish's size is a scale on its model, relative to the size the game draws it at today (<see cref="Normal"/>).
    /// </summary>
    public static class FishSize
    {
        public const float Normal = 1f;

        /// <summary>The smallest scale the admin site may set; smaller fish vanish in the water.</summary>
        public const float Smallest = 0.25f;

        /// <summary>The largest scale the admin site may set; a bigger fish swallows the float.</summary>
        public const float Largest = 4f;
    }
}
