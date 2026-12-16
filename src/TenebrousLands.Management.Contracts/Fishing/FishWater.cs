namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>Where a species lives. Decides which <see cref="FishCategory"/> it is caught in.</summary>
    public enum FishWater
    {
        /// <summary>Caught in lakes and rivers.</summary>
        Freshwater,
        /// <summary>Caught in the sea.</summary>
        Saltwater,

        /// <summary>Born in rivers, grows up at sea: caught in both lakes and rivers and the sea.</summary>
        Anadromous,
    }
}
