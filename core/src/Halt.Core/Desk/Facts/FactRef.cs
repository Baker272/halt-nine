#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Facts
{
    /// <summary>
    /// Points at one fact. It stays the same as long as the passenger is on the train, so screens
    /// and citations can hold on to it.
    /// </summary>
    public readonly struct FactRef : IEquatable<FactRef>
    {
        public FactRef(FactSource source, int index, FactField field)
        {
            Source = source;
            Index = index;
            Field = field;
        }

        public FactSource Source { get; }

        /// <summary>Which one of that source. See <see cref="FactSource"/>.</summary>
        public int Index { get; }

        public FactField Field { get; }

        public bool Equals(FactRef other) => Source == other.Source && Index == other.Index && Field == other.Field;

        public override bool Equals(object? obj) => obj is FactRef other && Equals(other);

        public override int GetHashCode() => unchecked((((int)Source * 31) + (int)Field) * 1000003) ^ Index;

        public override string ToString() => Source + "[" + Index + "]." + Field;

        internal const int StoredSize = (2 * sizeof(byte)) + sizeof(int);

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Source);
            writer.WriteInt(Index);
            writer.WriteByte((byte)Field);
        }

        internal static FactRef Read(StateReader reader) =>
            new FactRef((FactSource)reader.ReadByte(), reader.ReadInt(), (FactField)reader.ReadByte());
    }
}
