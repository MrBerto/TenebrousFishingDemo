namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>The body of <c>POST /admin/fish</c>: a custom fish drawn with the model of <see cref="BaseId"/>.</summary>
    public sealed class NewCustomFish
    {
        public string BaseId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Tint { get; set; } = FishTint.None;

        public float MinSize { get; set; } = FishSize.Normal;

        public float MaxSize { get; set; } = FishSize.Normal;

        public FishEdit AsEdit() => new FishEdit { Name = Name, Tint = Tint, MinSize = MinSize, MaxSize = MaxSize };
    }
}
