#nullable enable
using Halt.Core.Board;

namespace Halt.Core.Modifiers
{
    /// <summary>Kinds of numbers that seals, jobs, buildings, conditions, Auditors or deals can change.</summary>
    public enum QueryKind
    {
        /// <summary>Not a question. Asking it is a mistake in the code.</summary>
        None = 0,

        /// <summary>The Pressure a train arrives with.</summary>
        TrainPressure,

        /// <summary>What an action at the desk costs in Pressure. The subject is a <see cref="Desk.DeskTool"/>.</summary>
        DeskCost,

        /// <summary>What a day's pulls have to reach together.</summary>
        Duty,

        PullsPerTrain,

        ReflipsPerPull,

        PinsPerPull,
    }

    /// <summary>
    /// One question about a number, with what it is about. Use the details instead of adding a kind
    /// for every tool, suit or passenger. Ask it through <see cref="Queries"/>.
    /// </summary>
    public readonly struct Query
    {
        public Query(QueryKind kind, string subjectId = "", Suit? suit = null, int index = 0)
        {
            Kind = kind;
            SubjectId = subjectId;
            Suit = suit;
            Index = index;
        }

        public QueryKind Kind { get; }

        /// <summary>The tool, pattern or other thing it is about. Empty when the kind says it all.</summary>
        public string SubjectId { get; }

        public Suit? Suit { get; }

        /// <summary>Which one it is, such as the third pull. What it counts depends on the kind.</summary>
        public int Index { get; }
    }
}
