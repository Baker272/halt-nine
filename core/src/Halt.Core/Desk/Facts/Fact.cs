#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Facts
{
    /// <summary>One detail that can be looked at, compared, asked about and cited.</summary>
    public sealed class Fact
    {
        public Fact(FactRef reference, FactValue value, string subject = "")
        {
            Ref = reference;
            Value = value;
            Subject = subject;
        }

        public FactRef Ref { get; }

        public FactValue Value { get; }

        /// <summary>
        /// What the value is about when the source alone does not say it: the region or place a
        /// rulebook line covers, or the name of a hiding place on the plate. In a <see cref="Cases.Tell"/>, forbidden goods
        /// carry the name of the hiding place they lay in. Else empty.
        /// </summary>
        public string Subject { get; }

        public override string ToString() => Ref + (Subject.Length > 0 ? " (" + Subject + ")" : "") + " = " + Value;

        internal const int SmallestStoredSize = FactRef.StoredSize + FactValue.SmallestStoredSize + sizeof(int);

        internal void Write(StateWriter writer)
        {
            Ref.Write(writer);
            Value.Write(writer);
            writer.WriteString(Subject);
        }

        internal static Fact Read(StateReader reader) =>
            new Fact(FactRef.Read(reader), FactValue.Read(reader), reader.ReadString());
    }
}
