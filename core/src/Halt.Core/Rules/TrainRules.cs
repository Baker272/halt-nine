#nullable enable
using System.Collections.Generic;
using Halt.Core.Events;
using Halt.Core.State;

namespace Halt.Core.Rules
{
    internal static class TrainRules
    {
        /// <summary>
        /// Every case seed is drawn when the train arrives. How many passengers the player
        /// gets to therefore never changes who is on a later train.
        /// </summary>
        public static TrainState Arrive(int day, DeskRules rules, Randomness.RandomStreams random)
        {
            int passengers = rules.PassengersOnDay(day);
            var caseSeeds = new ulong[passengers];
            for (int i = 0; i < passengers; i++)
            {
                caseSeeds[i] = random.Cases.NextULong();
            }

            return new TrainState(caseSeeds, 0, checked(passengers * rules.PressurePerPassenger));
        }

        public static Rejection CallNextPassenger(RunState state, DeskRules rules, List<GameEvent> events)
        {
            TrainState train = state.Train;
            if (train.PassengersCalled == train.CaseSeeds.Count)
            {
                return Rejection.NoPassengersLeft;
            }

            if (train.Pressure < rules.CallPassengerCost)
            {
                return Rejection.NotEnoughPressure;
            }

            train.Pressure -= rules.CallPassengerCost;
            ulong caseSeed = train.CaseSeeds[train.PassengersCalled];
            train.PassengersCalled++;
            events.Add(new PassengerCalled(train.PassengersCalled, caseSeed, rules.CallPassengerCost, train.Pressure));
            return Rejection.None;
        }
    }
}
