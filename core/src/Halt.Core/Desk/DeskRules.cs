#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Flow;

namespace Halt.Core.Desk
{
    /// <summary>Numbers for the desk phase. The values come from content/rules/desk.json.</summary>
    public sealed class DeskRules
    {
        private readonly int[] _passengersByCircuit;

        public DeskRules(int pressurePerPassenger, int callPassengerCost, IReadOnlyList<int> passengersByCircuit)
        {
            if (pressurePerPassenger < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pressurePerPassenger));
            }

            if (callPassengerCost < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(callPassengerCost));
            }

            if (passengersByCircuit.Count != RunLayout.Circuits)
            {
                throw new ArgumentException("There must be one passenger count per circuit.", nameof(passengersByCircuit));
            }

            _passengersByCircuit = new int[passengersByCircuit.Count];
            for (int i = 0; i < _passengersByCircuit.Length; i++)
            {
                if (passengersByCircuit[i] < 1)
                {
                    throw new ArgumentOutOfRangeException(nameof(passengersByCircuit));
                }

                _passengersByCircuit[i] = passengersByCircuit[i];
            }

            PressurePerPassenger = pressurePerPassenger;
            CallPassengerCost = callPassengerCost;
        }

        public int PressurePerPassenger { get; }

        public int CallPassengerCost { get; }

        public int PassengersOnDay(int day) => _passengersByCircuit[RunLayout.CircuitOfDay(day) - 1];
    }
}
