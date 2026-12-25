#nullable enable
namespace Halt.Core.Board
{
    /// <summary>What a seal wants from the player. The texts are in content/strings under seal_today.</summary>
    public enum SealAskKind : byte
    {
        /// <summary>Flaps of one suit that score, pinned or not.</summary>
        SuitFlaps = 1,

        /// <summary>Evidence filed under one suit that scores.</summary>
        SuitPins,

        /// <summary>Any Evidence that scores.</summary>
        AnyPins,

        /// <summary>As many patterns as possible.</summary>
        AnyPattern,

        /// <summary>Patterns of one kind.</summary>
        Pattern,

        /// <summary>Patterns of one suit.</summary>
        SuitPatterns,

        /// <summary>Patterns of one kind in one suit.</summary>
        PatternInSuit,

        /// <summary>Patterns in one row.</summary>
        Row,

        /// <summary>Patterns of one suit in one row.</summary>
        SuitInRow,

        /// <summary>A number of different suits that score.</summary>
        ManySuits,

        /// <summary>Evidence that scores in a number of different rows.</summary>
        PinsInRows,

        /// <summary>The best board on one pull of the day.</summary>
        OnePull,
    }

    /// <summary>
    /// The plan that one effect of a seal asks for. The offer at Dawn compares these, and
    /// Halt.Content puts them into words.
    /// </summary>
    public sealed class SealAsk
    {
        internal SealAsk(SealAskKind kind, Suit? suit = null, int? row = null, PatternKind? pattern = null, int number = 0)
        {
            Kind = kind;
            Suit = suit;
            Row = row;
            Pattern = pattern;
            Number = number;
        }

        public SealAskKind Kind { get; }

        /// <summary>Null when any suit will do.</summary>
        public Suit? Suit { get; }

        /// <summary>Counts from 0 at the top. Null when any row will do.</summary>
        public int? Row { get; }

        /// <summary>Null when any pattern will do.</summary>
        public PatternKind? Pattern { get; }

        /// <summary>How many suits or rows it takes, or which pull it is, counted from 1. 0 for the other kinds.</summary>
        public int Number { get; }

        /// <summary>True when both want the same suit, the same row or the same pattern.</summary>
        internal bool Overlaps(SealAsk other) =>
            (Suit != null && Suit == other.Suit)
            || (Row != null && Row == other.Row)
            || (Pattern != null && Pattern == other.Pattern);
    }
}
