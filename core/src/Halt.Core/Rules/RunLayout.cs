#nullable enable
using System;

namespace Halt.Core.Rules
{
    /// <summary>The fixed shape of a full run: 6 circuits of 3 days. Days and circuits count from 1.</summary>
    public static class RunLayout
    {
        public const int Circuits = 6;
        public const int DaysPerCircuit = 3;
        public const int Days = Circuits * DaysPerCircuit;

        public static int CircuitOfDay(int day)
        {
            if (day < 1 || day > Days)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            return ((day - 1) / DaysPerCircuit) + 1;
        }
    }
}
