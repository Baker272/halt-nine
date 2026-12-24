#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core.Desk.Bags
{
    /// <summary>One thing in a bag: which, how it is turned and where its low corner lies.</summary>
    internal sealed class PackedItem
    {
        public const int SmallestStoredSize = sizeof(int) + (4 * sizeof(byte));

        public PackedItem(string goodsId, byte turn, byte x, byte y, byte z)
        {
            GoodsId = goodsId;
            Turn = turn;
            X = x;
            Y = y;
            Z = z;
        }

        public string GoodsId { get; }

        /// <summary>See <see cref="Turns"/>.</summary>
        public byte Turn { get; }

        public byte X { get; }

        public byte Y { get; }

        public byte Z { get; }

        /// <summary>
        /// The index of its fact. It follows from the place alone, so it says nothing about how many
        /// other things there are or which of them matters.
        /// </summary>
        public int FactIndex => X | (Y << 8) | (Z << 16);

        public void Write(StateWriter writer)
        {
            writer.WriteString(GoodsId);
            writer.WriteByte(Turn);
            writer.WriteByte(X);
            writer.WriteByte(Y);
            writer.WriteByte(Z);
        }

        public static PackedItem Read(StateReader reader)
        {
            string goodsId = reader.ReadString();
            byte turn = reader.ReadByte();
            if (turn >= Turns.Count)
            {
                throw new DataFormatException("A thing in a bag is turned in an unknown way.");
            }

            return new PackedItem(goodsId, turn, reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
        }
    }
}
