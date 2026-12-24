#nullable enable
using System.Collections.Generic;

namespace Halt.Content
{
    /// <summary>A seal as written in content/seals. The Board turns the effects into rules.</summary>
    public sealed class SealDefinition
    {
        internal SealDefinition(string id, string name, string text, int price, string rarity, IReadOnlyList<SealEffect> effects, string? unlock, bool tested)
        {
            Id = id;
            Name = name;
            Text = text;
            Price = price;
            Rarity = rarity;
            Effects = effects;
            Unlock = unlock;
            Tested = tested;
        }

        public string Id { get; }

        public string Name { get; }

        public string Text { get; }

        public int Price { get; }

        public string Rarity { get; }

        public IReadOnlyList<SealEffect> Effects { get; }

        /// <summary>What unlocks it in the Archive. Null when it is there from the start.</summary>
        public string? Unlock { get; }

        /// <summary>True when its numbers were part of a balance simulation.</summary>
        public bool Tested { get; }
    }

    public sealed class SealEffect
    {
        internal SealEffect(string pass, string per, string? pattern, string? suit, int amount)
        {
            Pass = pass;
            Per = per;
            Pattern = pattern;
            Suit = suit;
            Amount = amount;
        }

        /// <summary>add_proof, add_weight or multiply. See Master 6.4 for the order.</summary>
        public string Pass { get; }

        /// <summary>What it counts: pull, pattern or flap.</summary>
        public string Per { get; }

        /// <summary>Only count this pattern. Null means any.</summary>
        public string? Pattern { get; }

        /// <summary>Only count this suit. Null means any.</summary>
        public string? Suit { get; }

        /// <summary>The number to add. For multiply it is in thousandths, so 1250 means x1.25.</summary>
        public int Amount { get; }
    }
}
