#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Randomness;

namespace Halt.Core.Desk
{
    /// <summary>Numbers for the desk phase. The values come from content/rules/desk.json.</summary>
    public sealed class DeskRules
    {
        private readonly int[] _passengersByCircuit;
        private readonly int[] _valueBonusByCircuit;
        private readonly bool[] _isInUse;

        public DeskRules(
            int pressurePerPassenger,
            IReadOnlyList<int> passengersByCircuit,
            DeskCosts costs,
            DeskAllowances allowances,
            PassengerShares shares,
            string panelMaterial,
            ClothesRules clothes,
            NumberRange belongings,
            NumberRange evidenceValue,
            NumberRange coinValue,
            IReadOnlyList<int> valueBonusByCircuit,
            IReadOnlyList<Verdict> stampsInUse)
        {
            if (pressurePerPassenger < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(pressurePerPassenger));
            }

            _passengersByCircuit = OnePerCircuit(passengersByCircuit, 1, nameof(passengersByCircuit));
            _valueBonusByCircuit = OnePerCircuit(valueBonusByCircuit, 0, nameof(valueBonusByCircuit));
            PressurePerPassenger = pressurePerPassenger;
            Costs = costs;
            Allowances = allowances;
            Shares = shares;
            PanelMaterial = panelMaterial;
            Clothes = clothes;
            Belongings = belongings;
            EvidenceValue = evidenceValue;
            CoinValue = coinValue;
            _isInUse = new bool[(int)Verdict.Seal + 1];
            foreach (Verdict stamp in stampsInUse)
            {
                _isInUse[(int)stamp] = true;
            }

            if (!IsInUse(Verdict.Pass) || !IsInUse(Verdict.Refuse) || !IsInUse(Verdict.Detain))
            {
                throw new ArgumentException("The rulebook calls for PASS, REFUSE and DETAIN from the first day.", nameof(stampsInUse));
            }
        }

        public int PressurePerPassenger { get; }

        /// <summary>Before seals and other effects change them.</summary>
        public DeskCosts Costs { get; }

        public DeskAllowances Allowances { get; }

        public PassengerShares Shares { get; }

        /// <summary>The key of the voxel material that closes off compartments in a bag.</summary>
        public string PanelMaterial { get; }

        public ClothesRules Clothes { get; }

        /// <summary>How many things people pack.</summary>
        public NumberRange Belongings { get; }

        public NumberRange EvidenceValue { get; }

        public NumberRange CoinValue { get; }

        public int PassengersOnDay(int day) => _passengersByCircuit[RunLayout.CircuitOfDay(day) - 1];

        /// <summary>How much more flaps are worth later in the run.</summary>
        public int ValueBonusOnDay(int day) => _valueBonusByCircuit[RunLayout.CircuitOfDay(day) - 1];

        /// <summary>False for a stamp that nothing in the game needs yet.</summary>
        public bool IsInUse(Verdict stamp) => _isInUse[(int)stamp];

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

    /// <summary>How far honest papers may be off. Each one is a line in the rulebook.</summary>
    public readonly struct DeskAllowances
    {
        public DeskAllowances(int weight, int lean, int height)
        {
            Weight = weight;
            Lean = lean;
            Height = height;
        }

        /// <summary>In grams, for the waybill against the scale.</summary>
        public int Weight { get; }

        /// <summary>In grams, for the lean of a bag against what lies open in it.</summary>
        public int Lean { get; }

        /// <summary>In centimetres, for the passport against the person.</summary>
        public int Height { get; }
    }

    /// <summary>How common each type of passenger is. Only the proportions count.</summary>
    public readonly struct PassengerShares
    {
        private readonly int _clean;
        private readonly int _paperFault;
        private readonly int _smuggler;
        private readonly int _liar;

        public PassengerShares(int clean, int paperFault, int smuggler, int liar)
        {
            if (clean < 0 || paperFault < 0 || smuggler < 0 || liar < 0 || clean + paperFault + smuggler + liar == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(clean), "Shares are 0 or more, and one of them must be more.");
            }

            _clean = clean;
            _paperFault = paperFault;
            _smuggler = smuggler;
            _liar = liar;
        }

        internal bool HasSmugglers => _smuggler > 0;

        internal PassengerType Roll(RandomStream random)
        {
            int roll = random.Range(0, _clean + _paperFault + _smuggler + _liar);
            return roll < _clean ? PassengerType.Clean
                : roll < _clean + _paperFault ? PassengerType.PaperFault
                : roll < _clean + _paperFault + _smuggler ? PassengerType.Smuggler
                : PassengerType.Liar;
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

        internal int Roll(RandomStream random) => random.Range(Low, High + 1);
    }
}
