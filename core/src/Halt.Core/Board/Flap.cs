#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>Stored in saves. Never reuse or renumber one.</summary>
    public enum Suit : byte
    {
        Paper = 1,
        Goods = 2,
        Body = 3,
        Word = 4,
        Coin = 5,
        Soot = 6,
    }

    /// <summary>One tile of the Board: a suit and a value. Soot has no value.</summary>
    public readonly struct Flap : IEquatable<Flap>
    {
        public Flap(Suit suit, int value)
        {
            bool isSoot = suit == Suit.Soot;
            if (suit < Suit.Paper || suit > Suit.Soot || (isSoot ? value != 0 : value < 1))
            {
                throw new ArgumentException("There is no such flap.");
            }

            Suit = suit;
            Value = value;
        }

        public static Flap Soot => new Flap(Suit.Soot, 0);

        public Suit Suit { get; }

        public int Value { get; }

        public bool Equals(Flap other) => Suit == other.Suit && Value == other.Value;

        public override bool Equals(object? obj) => obj is Flap other && Equals(other);

        public override int GetHashCode() => ((int)Suit * 1000) + Value;

        public override string ToString() => Suit + " " + Value;

        internal void Write(StateWriter writer)
        {
            writer.WriteByte((byte)Suit);
            writer.WriteInt(Value);
        }

        internal static Flap Read(StateReader reader)
        {
            byte suit = reader.ReadByte();
            int value = reader.ReadInt();
            try
            {
                return new Flap((Suit)suit, value);
            }
            catch (ArgumentException e)
            {
                throw new DataFormatException(e.Message);
            }
        }
    }
}
