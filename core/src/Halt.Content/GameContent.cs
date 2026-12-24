#nullable enable
using System.Collections.Generic;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Content
{
    /// <summary>All content, loaded and checked.</summary>
    public sealed class GameContent
    {
        internal GameContent(GameRules rules, MaterialTable materials, IReadOnlyList<ModelDefinition> models, IReadOnlyList<SealDefinition> seals, IReadOnlyDictionary<string, string> strings)
        {
            Rules = rules;
            Materials = materials;
            Models = models;
            Seals = seals;
            Strings = strings;
        }

        public GameRules Rules { get; }

        public MaterialTable Materials { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<ModelDefinition> Models { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<SealDefinition> Seals { get; }

        /// <summary>Interface text by key.</summary>
        public IReadOnlyDictionary<string, string> Strings { get; }
    }
}
