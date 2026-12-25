#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;

namespace Halt.Core.Desk
{
    /// <summary>
    /// The conductor's tally: how many passengers of today's train have something wrong in their
    /// papers, their bag and their story (decision 103). It is worked out from what the detectors
    /// find, as the judge gets it, and never stored. Only what today's tools can find counts. It gives
    /// no total of guilty people and does not say when two counts belong to one person. Whoever got on
    /// after the count is in no row (decision 121).
    /// </summary>
    public sealed class TallyView
    {
        private static readonly Suit[] Suits = { Suit.Paper, Suit.Goods, Suit.Word };

        /// <param name="closed">What was wrong with each person who was counted and whose case is closed.</param>
        /// <param name="open">The same for those at the desk or still on the train.</param>
        /// <param name="hasUncounted">Whether somebody got on after the count.</param>
        /// <param name="isUncountedLeft">Whether that case is still open.</param>
        internal TallyView(
            IReadOnlyList<IReadOnlyList<Tell>> closed, IReadOnlyList<IReadOnlyList<Tell>> open, DeskTools owned, bool hasUncounted, bool isUncountedLeft)
        {
            HasUncounted = hasUncounted;
            IsUncountedLeft = isUncountedLeft;
            Rows = Suits.Select(suit => new TallyRow(suit, CountOf(suit, closed) + CountOf(suit, open), CountOf(suit, open))).ToArray();

            int CountOf(Suit suit, IReadOnlyList<IReadOnlyList<Tell>> people) =>
                people.Count(tells => tells.Any(tell => tell.Suit == suit && Fairness.CanBeFound(tell, owned)));
        }

        /// <summary>Always papers, goods, words, also when a count is zero.</summary>
        public IReadOnlyList<TallyRow> Rows { get; }

        /// <summary>True when the last passenger of this train got on after the count. They can be anybody.</summary>
        public bool HasUncounted { get; }

        /// <summary>True until that passenger's case is closed. The rows do not change when it is.</summary>
        public bool IsUncountedLeft { get; }
    }

    public sealed class TallyRow
    {
        internal TallyRow(Suit suit, int count, int left)
        {
            Suit = suit;
            Count = count;
            Left = left;
        }

        /// <summary>Paper for their papers, Goods for their bag, Word for their story.</summary>
        public Suit Suit { get; }

        /// <summary>How many passengers of the whole train have something of this kind wrong.</summary>
        public int Count { get; }

        /// <summary>The same for the people whose case is not closed. It changes only when a case closes.</summary>
        public int Left { get; }
    }
}
