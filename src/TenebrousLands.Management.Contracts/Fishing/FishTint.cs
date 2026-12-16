using System;
using System.Globalization;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>A fish's colour tint, written <c>#RRGGBB</c>. White leaves the fish's texture as it is.</summary>
    public static class FishTint
    {
        /// <summary>White: the texture as it is.</summary>
        public const string None = "#FFFFFF";

        /// <summary>Whether <paramref name="tint"/> is written <c>#RRGGBB</c>, in either case.</summary>
        public static bool IsValid(string tint)
        {
            if (tint == null || tint.Length != 7 || tint[0] != '#')
                return false;

            for (int i = 1; i < tint.Length; i++)
            {
                if (!Uri.IsHexDigit(tint[i]))
                    return false;
            }
            return true;
        }

        /// <summary>Upper-case form, so <c>#ff8800</c> and <c>#FF8800</c> are stored and compared as one colour.</summary>
        public static string Normalized(string tint) => tint.ToUpperInvariant();

        /// <summary>The three channels, 0..255. Call only on a tint that <see cref="IsValid"/> accepted.</summary>
        public static (byte Red, byte Green, byte Blue) Channels(string tint)
        {
            return (Channel(tint, 1), Channel(tint, 3), Channel(tint, 5));
        }

        private static byte Channel(string tint, int start)
        {
            return byte.Parse(tint.Substring(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }
}
