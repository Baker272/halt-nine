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
        private readonly int[] _valueBonusByCircuit;

        public DeskRules(
            int pressurePerPassenger,
            IReadOnlyList<int> passengersByCircuit,
            DeskCosts costs,
            int weightAllowance,
            string panelMaterial,
            NumberRange belongings,
            NumberRange evidenceValue,
            NumberRange coinValue,
            IReadOnlyList<int> valueBonusByCircuit)
        {
            if (pressurePerPassenger < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pressurePerPassenger));
            }

            _passengersByCircuit = OnePerCircuit(passengersByCircuit, 1, nameof(passengersByCircuit));
            _valueBonusByCircuit = OnePerCircuit(valueBonusByCircuit, 0, nameof(valueBonusByCircuit));
            PressurePerPassenger = pressurePerPassenger;
            Costs = costs;
            WeightAllowance = weightAllowance;
            PanelMaterial = panelMaterial;
            Belongings = belongings;
            EvidenceValue = evidenceValue;
            CoinValue = coinValue;
        }

        public int PressurePerPassenger { get; }

        /// <summary>Before seals and other effects change them.</summary>
        public DeskCosts Costs { get; }

        /// <summary>How many grams a waybill may be off.</summary>
        public int WeightAllowance { get; }

        /// <summary>The key of the voxel material that closes off compartments in a bag.</summary>
        public string PanelMaterial { get; }

        /// <summary>How many things people pack.</summary>
        public NumberRange Belongings { get; }

        public NumberRange EvidenceValue { get; }

        public NumberRange CoinValue { get; }

        public int PassengersOnDay(int day) => _passengersByCircuit[RunLayout.CircuitOfDay(day) - 1];

        /// <summary>How much more flaps are worth later in the run.</summary>
        public int ValueBonusOnDay(int day) => _valueBonusByCircuit[RunLayout.CircuitOfDay(day) - 1];

        private static int[] OnePerCircuit(IReadOnlyList<int> values, int lowest, string name)
        {
            if (values.Count != RunLayout.Circuits)
            {
                throw new ArgumentException("There must be one number per circuit.", name);
            }

            var copy = new int[values.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                if (values[i] < lowest)
                {
                    throw new ArgumentOutOfRangeException(name);
                }

                copy[i] = values[i];
            }

            return copy;
        }
    }

    /// <summary>Whole numbers from low to high, both included.</summary>
    public readonly struct NumberRange
    {
        public NumberRange(int low, int high)
        {
            if (high < low)
            {
                throw new ArgumentOutOfRangeException(nameof(high));
            }

            Low = low;
            High = high;
        }

        public int Low { get; }

        public int High { get; }

        internal int Roll(Randomness.RandomStream random) => random.Range(Low, High + 1);
    }
}
