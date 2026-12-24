#nullable enable
namespace Halt.Core.Modifiers
{
    public enum ModifierKind
    {
        /// <summary>Adds the amount, which may be negative.</summary>
        Add,

        /// <summary>Multiplies by the amount in thousandths, then rounds down.</summary>
        Multiply,

        /// <summary>The result is never below the amount.</summary>
        AtLeast,

        /// <summary>The result is never above the amount.</summary>
        AtMost,
    }

    /// <summary>One thing that changes a number, and where it comes from.</summary>
    public sealed class Modifier
    {
        /// <param name="sourceId">A content id, so the player can be told what did it.</param>
        public Modifier(string sourceId, ModifierKind kind, long amount)
        {
            SourceId = sourceId;
            Kind = kind;
            Amount = amount;
        }

        public string SourceId { get; }

        public ModifierKind Kind { get; }

        public long Amount { get; }
    }
}
