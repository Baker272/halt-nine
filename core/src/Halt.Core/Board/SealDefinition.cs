#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>A seal as written in content/seals.</summary>
    public sealed class SealDefinition
    {
        public SealDefinition(string id, string name, string text, int price, string rarity, IReadOnlyList<SealEffect> effects, string? unlock, bool tested)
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

        /// <summary>True when both ask for the same suit, row or pattern.</summary>
        internal bool Overlaps(SealDefinition other)
        {
            foreach (SealEffect mine in Effects)
            {
                foreach (SealEffect theirs in other.Effects)
                {
                    if (mine.Ask.Overlaps(theirs.Ask))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
