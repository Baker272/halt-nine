#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Serialization;

namespace Halt.Core.State
{
    /// <summary>The train standing at the platform.</summary>
    public sealed class TrainState
    {
        private readonly ulong[] _caseSeeds;

        internal TrainState(ulong[] caseSeeds, int passengersCalled, int pressure)
        {
            _caseSeeds = caseSeeds;
            PassengersCalled = passengersCalled;
            Pressure = pressure;
        }

        /// <summary>One seed per passenger. The whole case is generated from it.</summary>
        public IReadOnlyList<ulong> CaseSeeds => Array.AsReadOnly(_caseSeeds);

        public int PassengersCalled { get; internal set; }

        public int Pressure { get; internal set; }

        internal void Write(StateWriter writer)
        {
            writer.WriteInt(_caseSeeds.Length);
            foreach (ulong seed in _caseSeeds)
            {
                writer.WriteULong(seed);
            }

            writer.WriteInt(PassengersCalled);
            writer.WriteInt(Pressure);
        }

        internal static TrainState Read(StateReader reader)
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

            return new TrainState(seeds, called, pressure);
        }
    }
}
