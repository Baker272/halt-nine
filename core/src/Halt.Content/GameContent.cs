#nullable enable
using System.Collections.Generic;
using Halt.Core.Rules;

namespace Halt.Content
{
    /// <summary>All content, loaded and checked.</summary>
    public sealed class GameContent
    {
        internal GameContent(GameRules rules, IReadOnlyList<SealDefinition> seals, IReadOnlyDictionary<string, string> strings)
        {
            Rules = rules;
            Seals = seals;
            Strings = strings;
        }

        public GameRules Rules { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<SealDefinition> Seals { get; }

        /// <summary>Interface text by key.</summary>
        public IReadOnlyDictionary<string, string> Strings { get; }
    }
}
