#nullable enable
using System.Collections.Generic;
using Halt.Core.Randomness;
using Halt.Core.State;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Whom the conductor counted. The last passenger got on after the count and can be anybody
    /// (decision 121), and among those who were counted at least one has a wrong bag (decision 120).
    /// The first day of a first run has a cast of its own, and there everybody was counted.
    /// </summary>
    internal static class ConductorsCount
    {
        /// <summary>True when the last passenger of today's train is not in the tally.</summary>
        public static bool MissesTheLast(RunState state) => !FirstDay.IsToday(state);

        /// <summary>
        /// Turns somebody who was counted into a smuggler when there is none. Every seat is as likely as
        /// the next, so that neither good nor bad papers ever hint at a wrong bag.
        /// </summary>
        /// <remarks>
        /// Nothing books a seat before Phase 2. When the town starts to, a booked person can never be the
        /// one who is picked here, which a player could learn. Decide then how the pick treats them.
        /// </remarks>
        /// <param name="types">The types by seat. The last one was not counted.</param>
        /// <param name="booked">How many seats, from the first one, another part of the game has filled. They stay as they are.</param>
        public static void EnsureWrongBag(IList<PassengerType> types, int booked, int day, Rolls rolls)
        {
            int counted = types.Count - 1;
            for (int seat = 0; seat < counted; seat++)
            {
                if (types[seat] == PassengerType.Smuggler)
                {
                    return;
                }
            }

            if (booked < counted)
            {
                types[rolls.For(RollPurpose.SmugglerSeat, day, 0).Range(booked, counted)] = PassengerType.Smuggler;
            }
        }
    }
}
