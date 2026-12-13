namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>Where a species lives. Decides which <see cref="FishCategory"/> it is caught in.</summary>
    public enum FishWater
    {
        Freshwater,
        Saltwater,

        /// <summary>Born in rivers, grows up at sea: caught in both lakes and rivers and the sea.</summary>
        Anadromous,
    }
}
