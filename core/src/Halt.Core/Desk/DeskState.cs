#nullable enable
using System;
using Halt.Core.Serialization;

namespace Halt.Core.Desk
{
    /// <summary>
    /// The train at the platform and everyone on it. This holds the truth about each passenger, so
    /// it stays internal. Views and bots read <see cref="DeskView"/>.
    /// </summary>
    internal sealed class DeskState
    {
        /// <summary>Raise this whenever <see cref="Write"/> changes, even when the size stays the same.</summary>
        public const ushort LayoutVersion = 1;

        /// <summary>One seed per passenger. Each case is generated from its seed when the train arrives.</summary>
        public ulong[] CaseSeeds { get; set; } = Array.Empty<ulong>();

        public int PassengersCalled { get; set; }

        public int Pressure { get; set; }

        public void Clear()
        {
            CaseSeeds = Array.Empty<ulong>();
            PassengersCalled = 0;
            Pressure = 0;
        }

        public void Write(StateWriter writer)
        {
            writer.WriteInt(CaseSeeds.Length);
            foreach (ulong seed in CaseSeeds)
            {
                writer.WriteULong(seed);
            }

            writer.WriteInt(PassengersCalled);
            writer.WriteInt(Pressure);
        }

        public static DeskState Read(StateReader reader)
        {
            var seeds = new ulong[reader.ReadCount(sizeof(ulong))];
            for (int i = 0; i < seeds.Length; i++)
            {
                seeds[i] = reader.ReadULong();
            }

            int called = reader.ReadInt();
            int pressure = reader.ReadInt();
            if (called < 0 || called > seeds.Length || pressure < 0)
            {
                throw new DataFormatException("The train has impossible numbers.");
            }

            return new DeskState { CaseSeeds = seeds, PassengersCalled = called, Pressure = pressure };
        }
    }
}
