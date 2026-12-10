namespace FishingDemo.Contracts
{
    /// <summary>The body of <c>PUT /admin/fish/{id}</c>: the only things the admin site can change.</summary>
    public sealed class FishEdit
    {
        public string Tint { get; set; } = FishTint.None;

        public float MinSize { get; set; } = FishSize.Normal;

        public float MaxSize { get; set; } = FishSize.Normal;
    }
}
