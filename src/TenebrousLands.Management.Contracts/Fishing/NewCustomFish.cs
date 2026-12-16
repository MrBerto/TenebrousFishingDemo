namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>The body of <c>POST /admin/fish</c>: a custom fish drawn with the model of <see cref="BaseId"/>.</summary>
    public sealed class NewCustomFish
    {
        /// <inheritdoc cref="Fish.BaseId"/>
        public string BaseId { get; set; } = string.Empty;

        /// <summary>The name the admin gives the custom fish. No other fish may have it, whatever its case.</summary>
        public string Name { get; set; } = string.Empty;

        /// <inheritdoc cref="Fish.Tint"/>
        public string Tint { get; set; } = FishTint.None;

        /// <inheritdoc cref="Fish.MinSize"/>
        public float MinSize { get; set; } = FishSize.Normal;

        /// <inheritdoc cref="Fish.MaxSize"/>
        public float MaxSize { get; set; } = FishSize.Normal;

        /// <summary>The fields <see cref="FishEditRules"/> checks on every fish, as an edit.</summary>
        public FishEdit AsEdit() => new FishEdit { Name = Name, Tint = Tint, MinSize = MinSize, MaxSize = MaxSize };
    }
}
