#nullable enable
using System.Collections.Generic;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Which theme a day has and who talks about it. Both follow from the seed alone, before anyone
    /// decides who is guilty, so nothing about them has to be saved.
    /// </summary>
    internal static class ThemeOfDay
    {
        /// <summary>How many passengers a day say something about their train.</summary>
        public const int Talkers = 2;

        /// <summary>
        /// The first day has none. After that every theme comes up once before one comes up again, and
        /// never on two days in a row.
        /// </summary>
        public static DayTheme? Of(int day, Rolls rolls, IReadOnlyList<DayTheme> themes)
        {
            if (day <= 1 || day > RunLayout.Days || themes.Count == 0)
            {
                return null;
            }

            int place = day - 2;
            DayTheme? last = null;
            for (int round = 0; ; round++)
            {
                var order = new List<DayTheme>(themes);
                rolls.For(RollPurpose.DayThemes, 0, round).Shuffle(order);
                if (order.Count > 1 && order[0] == last)
                {
                    (order[0], order[1]) = (order[1], order[0]);
                }

                if (place < order.Count)
                {
                    return order[place];
                }

                place -= order.Count;
                last = order[order.Count - 1];
            }
        }

        /// <param name="seat">From 0, in the order in which people are called.</param>
        /// <param name="seats">How many people the day's train brings.</param>
        public static bool Mentions(int seat, int seats, int day, Rolls rolls)
        {
            var order = new List<int>();
            for (int i = 0; i < seats; i++)
            {
                order.Add(i);
            }

            rolls.For(RollPurpose.ThemeTalkers, day, 0).Shuffle(order);
            int place = order.IndexOf(seat);
            return place >= 0 && place < Talkers;
        }
    }
}
