namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// A fish's size is a scale on its model, relative to the size the game draws it at today (<see cref="Normal"/>).
    /// Each species has its own limits: see <see cref="BaseFish.SmallestSize"/> and <see cref="BaseFish.LargestSize"/>.
    /// </summary>
    public static class FishSize
    {
        /// <summary>The size the game draws a model at today.</summary>
        public const float Normal = 1f;
    }
}
