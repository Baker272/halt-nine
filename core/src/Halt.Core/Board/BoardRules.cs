#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Flow;

namespace Halt.Core.Board
{
    /// <summary>What one pattern is worth.</summary>
    public readonly struct PatternValue
    {
        public PatternValue(int proof, int weight)
        {
            Proof = proof;
            Weight = weight;
        }

        public int Proof { get; }

        public int Weight { get; }
    }

    /// <summary>Numbers for the Board. The values come from content/rules/board.json.</summary>
    public sealed class BoardRules
    {
        private readonly int[] _dutyByCircuit;
        private readonly int[] _dutyByDayOfCircuit;
        private readonly PatternValue[] _patterns;
        private readonly int[] _firstRunReflips;

        /// <param name="reflipPrice">In Pressure. 0 means that no re-flip can be bought.</param>
        /// <param name="mostExhibitPins">0 means that finds earn no pins.</param>
        /// <param name="firstRunReflips">Free re-flips on top for each pull, for the first days of a first run.</param>
        /// <param name="dutyByCircuit">The Duty of a Local train.</param>
        /// <param name="dutyByDayOfCircuit">In thousandths of the Local Duty, for each day of a circuit.</param>
        /// <param name="patterns">One per <see cref="PatternKind"/>, in the order of their numbers.</param>
        public BoardRules(
            int pullsPerTrain,
            int reflipsPerPull,
            int reflipPrice,
            IReadOnlyList<int> firstRunReflips,
            int pinsPerPull,
            int mostExhibitPins,
            int pinsForOpenGoods,
            int pinsForHiddenGoods,
            int trueSuitBonus,
            int sealsOffered,
            int rackSlots,
            IReadOnlyList<int> dutyByCircuit,
            IReadOnlyList<int> dutyByDayOfCircuit,
            IReadOnlyList<PatternValue> patterns)
        {
            if (pullsPerTrain < 1 || reflipsPerPull < 0 || reflipPrice < 0 || pinsPerPull < 0 || mostExhibitPins < 0 || pinsForOpenGoods < 0 || pinsForHiddenGoods < 0 || trueSuitBonus < 0 || sealsOffered < 0 || rackSlots < 0)
            {
                throw new ArgumentException("The Board has impossible numbers.");
            }

            PullsPerTrain = pullsPerTrain;
            ReflipsPerPull = reflipsPerPull;
            ReflipPrice = reflipPrice;
            PinsPerPull = pinsPerPull;
            MostExhibitPins = mostExhibitPins;
            PinsForOpenGoods = pinsForOpenGoods;
            PinsForHiddenGoods = pinsForHiddenGoods;
            _firstRunReflips = new int[firstRunReflips.Count];
            for (int i = 0; i < _firstRunReflips.Length; i++)
            {
                _firstRunReflips[i] = firstRunReflips[i] >= 0 ? firstRunReflips[i] : throw new ArgumentOutOfRangeException(nameof(firstRunReflips));
            }

            TrueSuitBonus = trueSuitBonus;
            SealsOffered = sealsOffered;
            RackSlots = rackSlots;
            _dutyByCircuit = CopyPositive(dutyByCircuit, RunLayout.Circuits, nameof(dutyByCircuit));
            _dutyByDayOfCircuit = CopyPositive(dutyByDayOfCircuit, RunLayout.DaysPerCircuit, nameof(dutyByDayOfCircuit));
            if (patterns.Count != (int)PatternKind.Crossing)
            {
                throw new ArgumentException("Every pattern needs a value.", nameof(patterns));
            }

            _patterns = new PatternValue[patterns.Count];
            for (int i = 0; i < _patterns.Length; i++)
            {
                _patterns[i] = patterns[i];
            }
        }

        public int PullsPerTrain { get; }

        /// <summary>The free ones.</summary>
        public int ReflipsPerPull { get; }

        /// <summary>The Pressure for a re-flip once the free ones of a pull are used. 0 when none can be bought.</summary>
        public int ReflipPrice { get; }

        public int PinsPerPull { get; }

        /// <summary>How many pins a pull can get on top from <see cref="Exhibit"/>s.</summary>
        public int MostExhibitPins { get; }

        /// <summary>The pins of an <see cref="Exhibit"/> that lay open in the bag.</summary>
        public int PinsForOpenGoods { get; }

        /// <summary>The pins of an <see cref="Exhibit"/> that lay in a hiding place.</summary>
        public int PinsForHiddenGoods { get; }

        /// <summary>Added to the value of Evidence that is filed under its true suit.</summary>
        public int TrueSuitBonus { get; }

        /// <summary>How many seals the player can choose from at Dawn.</summary>
        public int SealsOffered { get; }

        /// <summary>How many seals fit on the rack.</summary>
        public int RackSlots { get; }

        public PatternValue ValueOf(PatternKind kind) => _patterns[(int)kind - 1];

        /// <summary>Free re-flips for each pull before anything changes them.</summary>
        public int FreeReflipsOn(int day, bool isFirstRun) =>
            ReflipsPerPull + (isFirstRun && day <= _firstRunReflips.Length ? _firstRunReflips[day - 1] : 0);

        /// <summary>The Duty before anything changes it.</summary>
        public int DutyOnDay(int day)
        {
            int local = _dutyByCircuit[RunLayout.CircuitOfDay(day) - 1];
            int thousandths = _dutyByDayOfCircuit[(day - 1) % RunLayout.DaysPerCircuit];
            return checked((int)((long)local * thousandths / 1000));
        }

        private static int[] CopyPositive(IReadOnlyList<int> values, int count, string name)
        {
            if (values.Count != count)
            {
                throw new ArgumentException("There must be " + count + " numbers.", name);
            }

            var copy = new int[count];
            for (int i = 0; i < count; i++)
            {
                if (values[i] < 1)
                {
                    throw new ArgumentOutOfRangeException(name);
                }

                copy[i] = values[i];
            }

            return copy;
        }
    }
}
