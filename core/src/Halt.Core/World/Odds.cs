#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Randomness;

namespace Halt.Core.World
{
    /// <summary>
    /// How likely each thing is when one of several is picked. Things that are not listed have the
    /// usual weight, so new content takes part without anyone changing this. Nothing is ever ruled out.
    /// </summary>
    public sealed class Odds
    {
        /// <summary>What everything weighs that is not listed.</summary>
        public const int UsualWeight = 10;

        public const int LowestWeight = 1;
        public const int HighestWeight = 1000;

        /// <summary>Everything is as likely as everything else.</summary>
        public static readonly Odds Even = new Odds(new Dictionary<string, int>());

        private readonly IReadOnlyDictionary<string, int> _weights;

        public Odds(IReadOnlyDictionary<string, int> weights)
        {
            foreach (int weight in weights.Values)
            {
                if (weight < LowestWeight || weight > HighestWeight)
                {
                    throw new ArgumentOutOfRangeException(nameof(weights));
                }
            }

            _weights = weights;
        }

        /// <summary>The ids that have a weight of their own, in no order that counts.</summary>
        public IEnumerable<string> Listed => _weights.Keys;

        public int WeightOf(string id) => _weights.TryGetValue(id, out int weight) ? weight : UsualWeight;

        /// <summary>One entry of a list that is not empty.</summary>
        public T Pick<T>(IReadOnlyList<T> list, Func<T, string> idOf, RandomStream random) =>
            _weights.Count == 0 ? random.Pick(list) : list[RollPlace(list, idOf, random)];

        /// <summary>Puts the list in a random order in which likely things tend to come first.</summary>
        public void Shuffle<T>(List<T> list, Func<T, string> idOf, RandomStream random)
        {
            if (_weights.Count == 0)
            {
                random.Shuffle(list);
                return;
            }

            var left = new List<T>(list);
            for (int i = 0; i < list.Count; i++)
            {
                int place = RollPlace(left, idOf, random);
                list[i] = left[place];
                left.RemoveAt(place);
            }
        }

        private int RollPlace<T>(IReadOnlyList<T> list, Func<T, string> idOf, RandomStream random)
        {
            int all = 0;
            foreach (T entry in list)
            {
                all += WeightOf(idOf(entry));
            }

            int roll = random.Range(0, all);
            int place = 0;
            while (roll >= WeightOf(idOf(list[place])))
            {
                roll -= WeightOf(idOf(list[place]));
                place++;
            }

            return place;
        }
    }
}
