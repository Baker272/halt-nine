#nullable enable
using System.Collections.Generic;
using Halt.Core.Rules;

namespace Halt.Content
{
    /// <summary>All content, loaded and checked.</summary>
    public sealed class GameContent
    {
        internal GameContent(GameRules rules, IReadOnlyList<RigDefinition> rigs, IReadOnlyDictionary<string, string> strings)
        {
            Rules = rules;
            Rigs = rigs;
            Strings = strings;
        }

        public GameRules Rules { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<RigDefinition> Rigs { get; }

        /// <summary>Interface text by key.</summary>
        public IReadOnlyDictionary<string, string> Strings { get; }
    }
}
