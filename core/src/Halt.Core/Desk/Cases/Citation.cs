#nullable enable
using Halt.Core.Desk.Facts;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Cases
{
    /// <summary>What the player claims is wrong: one fact, or two that clash.</summary>
    public sealed class Citation
    {
        internal const int SmallestStoredSize = FactRef.StoredSize + sizeof(byte);

        internal Citation(FactRef first, FactRef? second)
        {
            First = first;
            Second = second;
        }

        public FactRef First { get; }

        public FactRef? Second { get; }

        /// <summary>What it says is wrong. This never tells whether that is true.</summary>
        public ClaimMeaning Meaning => ClaimReader.MeaningOf(First, Second);

        /// <summary>The order of the two facts does not matter.</summary>
        internal bool IsSameAs(FactRef first, FactRef? second) =>
            (First.Equals(first) && Nullable(Second, second)) ||
            (second != null && Second != null && First.Equals(second.Value) && Second.Value.Equals(first));

        internal void Write(StateWriter writer)
        {
            First.Write(writer);
            WriteOptional(writer, Second);
        }

        internal static Citation Read(StateReader reader) => new Citation(FactRef.Read(reader), ReadOptional(reader));

        internal static void WriteOptional(StateWriter writer, FactRef? reference)
        {
            writer.WriteBool(reference != null);
            reference?.Write(writer);
        }

        internal static FactRef? ReadOptional(StateReader reader) => reader.ReadBool() ? FactRef.Read(reader) : (FactRef?)null;

        private static bool Nullable(FactRef? a, FactRef? b) => a == null ? b == null : b != null && a.Value.Equals(b.Value);
    }
}
