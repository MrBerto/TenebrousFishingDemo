namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>The body of <c>PUT /admin/fish/{id}</c>: the only things the admin site can change.</summary>
    public sealed class FishEdit
    {
        /// <summary>A custom fish may be renamed; a default fish must send its own name unchanged.</summary>
        public string Name { get; set; } = string.Empty;

        /// <inheritdoc cref="Fish.Tint"/>
        public string Tint { get; set; } = FishTint.None;

        /// <inheritdoc cref="Fish.MinSize"/>
        public float MinSize { get; set; } = FishSize.Normal;

        /// <inheritdoc cref="Fish.MaxSize"/>
        public float MaxSize { get; set; } = FishSize.Normal;
    }
}
