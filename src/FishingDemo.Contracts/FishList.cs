using System;
using System.Collections.Generic;

namespace FishingDemo.Contracts
{
    /// <summary>The body of <c>GET /fish</c>: every lake fish, and the newest edit time among them.</summary>
    public sealed class FishList
    {
        /// <summary>The newest <see cref="LakeFish.UpdatedAt"/> in <see cref="Fish"/>; also the response's ETag.</summary>
        public DateTime Version { get; set; }

        public List<LakeFish> Fish { get; set; } = new List<LakeFish>();
    }
}
