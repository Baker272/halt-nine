#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Desk
{
    /// <summary>The clothes at the bottom of every bag. The values come from content/rules/desk.json.</summary>
    public sealed class ClothesRules
    {
        public ClothesRules(IReadOnlyList<string> covers, string light, string heavy, NumberRange height, NumberRange unseenGrams)
        {
            Covers = covers;
            Light = light;
            Heavy = heavy;
            Height = height;
            UnseenGrams = unseenGrams;
        }

        /// <summary>The keys of the voxel materials that show.</summary>
        public IReadOnlyList<string> Covers { get; }

        /// <summary>The key of the lightest cloth folded inside, where nobody sees it.</summary>
        public string Light { get; }

        /// <summary>The key of the heaviest cloth folded inside.</summary>
        public string Heavy { get; }

        /// <summary>How high one folded piece lies, in voxels.</summary>
        public NumberRange Height { get; }

        /// <summary>
        /// How much cloth is folded inside all pieces of a bag together. The lowest number has to be
        /// more than something forbidden of each class weighs, or careful smugglers would only be found
        /// with heavy clothes.
        /// </summary>
        public NumberRange UnseenGrams { get; }
    }
}
