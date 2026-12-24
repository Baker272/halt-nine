#nullable enable
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.Board
{
    /// <summary>
    /// The flaps the player owns. The desk adds to it after a verdict and the Board uses it up.
    /// This is the only thing those two areas share.
    /// </summary>
    internal sealed class FlapStock
    {
        /// <summary>Raise this whenever <see cref="Write"/> changes, even when the size stays the same.</summary>
        public const ushort LayoutVersion = 1;

        private const int LowestStartValue = 1;
        private const int HighestStartValue = 6;
        private const int SmallestFlap = sizeof(byte) + sizeof(int);

        private FlapStock(List<Flap> pool, List<Flap> evidence)
        {
            Pool = pool;
            Evidence = evidence;
        }

        /// <summary>What the Board shuffles. Soot lands here.</summary>
        public List<Flap> Pool { get; }

        /// <summary>Earned from right verdicts, Coin included. Pinned by hand. Never holds Soot.</summary>
        public List<Flap> Evidence { get; }

        public static FlapStock New()
        {
            var pool = new List<Flap>();
            for (Suit suit = Suit.Paper; suit <= Suit.Coin; suit++)
            {
                for (int value = LowestStartValue; value <= HighestStartValue; value++)
                {
                    pool.Add(new Flap(suit, value));
                }
            }

            return new FlapStock(pool, new List<Flap>());
        }

        public void Write(StateWriter writer)
        {
            WriteList(writer, Pool);
            WriteList(writer, Evidence);
        }

        public static FlapStock Read(StateReader reader)
        {
            var stock = new FlapStock(ReadList(reader), ReadList(reader));
            if (stock.Evidence.Contains(Flap.Soot))
            {
                throw new DataFormatException("Soot is never Evidence.");
            }

            return stock;
        }

        private static void WriteList(StateWriter writer, List<Flap> flaps)
        {
            writer.WriteInt(flaps.Count);
            foreach (Flap flap in flaps)
            {
                flap.Write(writer);
            }
        }

        private static List<Flap> ReadList(StateReader reader)
        {
            int count = reader.ReadCount(SmallestFlap);
            var flaps = new List<Flap>(count);
            for (int i = 0; i < count; i++)
            {
                flaps.Add(Flap.Read(reader));
            }

            return flaps;
        }
    }
}
