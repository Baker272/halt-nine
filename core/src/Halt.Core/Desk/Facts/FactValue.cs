#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Facts
{
    /// <summary>What a value is, and so how to show it. Stored in saves. Never reuse or renumber one.</summary>
    public enum FactKind : byte
    {
        /// <summary>A day number for <see cref="World.Calendar"/>.</summary>
        Date = 1,

        /// <summary>From 0 to 6.</summary>
        Weekday = 2,

        /// <summary>In grams.</summary>
        Weight = 3,

        /// <summary>A length of time in days.</summary>
        Days = 4,

        /// <summary>A plain number.</summary>
        Number = 5,

        /// <summary>In centimetres.</summary>
        Height = 6,

        /// <summary>The text is a person's name as it is spelled there.</summary>
        Name = 7,

        /// <summary>The number is a <see cref="DocumentKind"/>.</summary>
        Document = 8,

        /// <summary>The number is a <see cref="Reply"/>.</summary>
        Reply = 9,

        /// <summary>In grams, right against left. Below 0 the left end is heavier.</summary>
        SideLean = 10,

        /// <summary>In grams, back against front. Below 0 the front is heavier.</summary>
        DepthLean = 11,

        /// <summary>The number is a <see cref="FactField"/>.</summary>
        Field = 12,

        /// <summary>The number is a <see cref="Cases.Verdict"/>.</summary>
        Verdict = 13,

        // For these the text is an id that WorldDefinition.NameOf knows.
        Region = 20,
        SealShape = 21,
        Place = 22,
        Landmark = 23,
        Purpose = 24,
        Hat = 25,
        Scar = 26,
        Goods = 27,
    }

    /// <summary>A typed value: a number or an id, never a sentence.</summary>
    public readonly struct FactValue : IEquatable<FactValue>
    {
        private readonly string? _text;

        private FactValue(FactKind kind, int number, string text)
        {
            Kind = kind;
            Number = number;
            _text = text;
        }

        public FactKind Kind { get; }

        /// <summary>0 when the value is a name or an id.</summary>
        public int Number { get; }

        /// <summary>Empty when the value is a number.</summary>
        public string Text => _text ?? "";

        public static FactValue Of(FactKind kind, int number) => new FactValue(kind, number, "");

        public static FactValue Of(FactKind kind, string text) => new FactValue(kind, 0, text);

        public bool Equals(FactValue other) => Kind == other.Kind && Number == other.Number && Text == other.Text;

        public override bool Equals(object? obj) => obj is FactValue other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 1000003) ^ Number ^ (Text.Length << 24);

        public override string ToString() => Kind + " " + (Text.Length > 0 ? Text : Number.ToString(System.Globalization.CultureInfo.InvariantCulture));

        internal const int SmallestStoredSize = sizeof(byte) + (2 * sizeof(int));

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteInt(Number);
            writer.WriteString(Text);
        }

        internal static FactValue Read(StateReader reader) =>
            new FactValue((FactKind)reader.ReadByte(), reader.ReadInt(), reader.ReadString());
    }
}
