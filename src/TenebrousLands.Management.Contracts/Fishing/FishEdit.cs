namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>The body of <c>PUT /admin/fish/{id}</c>: the only things the admin site can change.</summary>
    public sealed class FishEdit
    {
        /// <summary>A custom fish may be renamed; a default fish must send its own name unchanged.</summary>
        public string Name { get; set; } = string.Empty;

        public string Tint { get; set; } = FishTint.None;

        public float MinSize { get; set; } = FishSize.Normal;

        public float MaxSize { get; set; } = FishSize.Normal;
    }
}
