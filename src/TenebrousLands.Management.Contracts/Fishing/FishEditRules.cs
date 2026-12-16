using System;
using System.Collections.Generic;

namespace TenebrousLands.Management.Contracts.Fishing
{
    /// <summary>
    /// What makes a <see cref="FishEdit"/> or a <see cref="NewCustomFish"/> acceptable. The API refuses one that breaks
    /// these, and the game applies the same rules to whatever it loads, so a bad list can never reach the lake.
    /// Mirrored in the admin site's <c>fish.ts</c>; change both together.
    /// </summary>
    public static class FishEditRules
    {
        /// <summary>A JSON field name, as the keys of <see cref="Problems(FishEdit, Fish)"/> spell it.</summary>
        public const string BaseIdField = "baseId";
        /// <inheritdoc cref="BaseIdField"/>
        public const string NameField = "name";
        /// <inheritdoc cref="BaseIdField"/>
        public const string TintField = "tint";
        /// <inheritdoc cref="BaseIdField"/>
        public const string MinSizeField = "minSize";
        /// <inheritdoc cref="BaseIdField"/>
        public const string MaxSizeField = "maxSize";

        /// <summary>The most characters a name may have, after <see cref="NormalizedName"/>.</summary>
        public const int LongestName = 40;

        /// <summary>How many custom fish the list may hold, so the admin site and the game's list stay manageable.</summary>
        public const int MostCustomFish = 30;

        /// <summary>Each broken rule of an edit to <paramref name="current"/>, keyed by the JSON field. Empty when acceptable.</summary>
        public static Dictionary<string, string[]> Problems(FishEdit edit, Fish current)
        {
            var baseFish = BaseFishCatalog.Find(current.BaseId);
            if (baseFish == null)
                return UnknownBase(current.BaseId);

            var problems = Problems(edit, baseFish);
            if (!current.IsCustom && !problems.ContainsKey(NameField) && NormalizedName(edit.Name) != current.Name)
                problems[NameField] = new[] { "A default fish keeps its species name." };
            return problems;
        }

        /// <summary>Each broken rule of a new custom fish, keyed by the JSON field. Empty when acceptable.</summary>
        public static Dictionary<string, string[]> Problems(NewCustomFish fish)
        {
            var baseFish = BaseFishCatalog.Find(fish.BaseId);
            return baseFish == null ? UnknownBase(fish.BaseId) : Problems(fish.AsEdit(), baseFish);
        }

        /// <summary>Whether a fish the game loaded is one the API could have stored.</summary>
        public static bool IsAcceptable(Fish fish)
        {
            var asEdit = new FishEdit { Name = fish.Name, Tint = fish.Tint, MinSize = fish.MinSize, MaxSize = fish.MaxSize };
            return Problems(asEdit, fish).Count == 0;
        }

        /// <summary>The name as it is stored: without the spaces around it.</summary>
        public static string NormalizedName(string name) => name == null ? string.Empty : name.Trim();

        private static Dictionary<string, string[]> Problems(FishEdit edit, BaseFish baseFish)
        {
            var problems = new Dictionary<string, string[]>();

            var name = NormalizedName(edit.Name);
            if (name.Length == 0)
                problems[NameField] = new[] { "A fish needs a name." };
            else if (name.Length > LongestName)
                problems[NameField] = new[] { $"A name can be at most {LongestName} characters." };

            if (!FishTint.IsValid(edit.Tint))
                problems[TintField] = new[] { "Tint must be a colour written #RRGGBB." };

            AddSizeProblem(problems, MinSizeField, edit.MinSize, baseFish);
            AddSizeProblem(problems, MaxSizeField, edit.MaxSize, baseFish);

            if (!problems.ContainsKey(MinSizeField) && !problems.ContainsKey(MaxSizeField) && edit.MinSize > edit.MaxSize)
                problems[MinSizeField] = new[] { "The smallest size cannot be larger than the largest size." };

            return problems;
        }

        private static Dictionary<string, string[]> UnknownBase(string baseId)
        {
            return new Dictionary<string, string[]> { [BaseIdField] = new[] { $"There is no base fish '{baseId}'." } };
        }

        private static void AddSizeProblem(Dictionary<string, string[]> problems, string field, float size, BaseFish baseFish)
        {
            if (float.IsNaN(size) || size < baseFish.SmallestSize || size > baseFish.LargestSize)
            {
                problems[field] = new[]
                {
                    FormattableString.Invariant(
                        $"A {baseFish.Name}'s size must be between {baseFish.SmallestSize} and {baseFish.LargestSize} times the normal size."),
                };
            }
        }
    }
}
