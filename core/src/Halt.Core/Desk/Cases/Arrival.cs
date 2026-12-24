#nullable enable
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.State;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Decides who is on a train. Everything is decided on arrival, so what the player does never changes it.</summary>
    internal static class Arrival
    {
        /// <summary>How many streams each person may use up. See <see cref="RollPurpose.CaseSeed"/>.</summary>
        private const int StreamsPerPerson = 100;

        public static void Fill(RunState state, GameRules rules)
        {
            DeskState desk = state.Desk;
            int day = state.Flow.Day;
            int seats = rules.Desk.PassengersOnDay(day);
            while (desk.Train.Count < seats)
            {
                var type = PassengerType.Clean;
                if (desk.Expected.Count > 0)
                {
                    type = desk.Expected[0];
                    desk.Expected.RemoveAt(0);
                }

                int id = desk.NextPersonId++;
                RandomStream random = state.Rolls.For(RollPurpose.CaseSeed, day, id * StreamsPerPerson);
                desk.Train.Add(CaseBuilder.Build(id, type, Calendar.DateOfDay(day), random, rules));
            }
        }
    }
}
