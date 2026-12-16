using System;
using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>The body of <c>GET /fish</c>: every fish, default and custom, and the list's version.</summary>
    public sealed class FishList
    {
        /// <summary>
        /// When the list last changed: a fish added, edited or deleted. Never moves back, and is also the response's
        /// ETag. At least the newest <c>UpdatedAt</c> in the list.
        /// </summary>
        public DateTime Version { get; set; }

        /// <summary>Every fish, the default fish first, then the custom ones.</summary>
        public List<Fish> Fish { get; set; } = new List<Fish>();
    }
}
