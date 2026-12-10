using System.Collections.Generic;

namespace FishingDemo.Contracts
{
    /// <summary>
    /// What makes a <see cref="FishEdit"/> acceptable. The API refuses an edit that breaks these, and the game applies the
    /// same rules to whatever it loads, so a bad list can never reach the lake.
    /// </summary>
    public static class FishEditRules
    {
        public const string TintField = "tint";
        public const string MinSizeField = "minSize";
        public const string MaxSizeField = "maxSize";

        /// <summary>Each broken rule, keyed by the JSON field it concerns. Empty when the edit is acceptable.</summary>
        public static Dictionary<string, string[]> Problems(FishEdit edit)
        {
            var problems = new Dictionary<string, string[]>();

            if (!FishTint.IsValid(edit.Tint))
                problems[TintField] = new[] { "Tint must be a colour written #RRGGBB." };

            AddSizeProblem(problems, MinSizeField, edit.MinSize);
            AddSizeProblem(problems, MaxSizeField, edit.MaxSize);

            if (!problems.ContainsKey(MinSizeField) && !problems.ContainsKey(MaxSizeField) && edit.MinSize > edit.MaxSize)
                problems[MinSizeField] = new[] { "The smallest size cannot be larger than the largest size." };

            return problems;
        }

        public static bool IsAcceptable(LakeFish fish)
        {
            return Problems(new FishEdit { Tint = fish.Tint, MinSize = fish.MinSize, MaxSize = fish.MaxSize }).Count == 0;
        }

        private static void AddSizeProblem(Dictionary<string, string[]> problems, string field, float size)
        {
            if (float.IsNaN(size) || size < FishSize.Smallest || size > FishSize.Largest)
                problems[field] = new[] { $"Size must be between {FishSize.Smallest} and {FishSize.Largest} times the normal size." };
        }
    }
}
