#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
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

        /// <summary>More tries than anyone should ever need. The first one nearly always works.</summary>
        private const int MostTries = 10;

        /// <param name="costs">What the tools cost today, which the fairness check needs.</param>
        public static void Fill(RunState state, GameRules rules, DeskCosts costs)
        {
            DeskState desk = state.Desk;
            int day = state.Flow.Day;
            var names = new NameList(state.Rolls, rules.World.People);
            DayTheme theme = ThemeOfDay.Of(day, state.Rolls, rules.World.Themes) ?? DayTheme.Ordinary;
            int seats = rules.Desk.PassengersOnDay(day);
            IReadOnlyList<Lesson>? cast = FirstDay.IsToday(state) ? FirstDay.Cast(state.Rolls, seats) : null;
            PassengerType[] types = RollTypes(state, rules, cast, seats);
            for (int seat = 0; seat < seats; seat++)
            {
                desk.Train.Add(BuildFairly(desk.NextPersonId++, types[seat], cast == null ? Lesson.None : cast[seat], theme, names, state, rules, costs));
            }
        }

        private static PassengerType[] RollTypes(RunState state, GameRules rules, IReadOnlyList<Lesson>? cast, int seats)
        {
            List<PassengerType> expected = state.Desk.Expected;
            int day = state.Flow.Day;
            int booked = cast == null ? Math.Min(expected.Count, seats) : 0;
            var types = new PassengerType[seats];
            for (int seat = 0; seat < seats; seat++)
            {
                PassengerType usual = rules.Desk.Shares.Roll(state.Rolls.For(RollPurpose.PassengerTypes, day, seat));
                types[seat] = cast != null ? FirstDay.TypeFor(cast[seat], usual) : seat < booked ? expected[seat] : usual;
            }

            expected.RemoveRange(0, booked);
            if (ConductorsCount.MissesTheLast(state) && rules.Desk.Shares.HasSmugglers)
            {
                ConductorsCount.EnsureWrongBag(types, booked, day, state.Rolls);
            }

            return types;
        }

        /// <summary>Builds the case again with the next stream when the check finds it unfair.</summary>
        private static PersonRecord BuildFairly(
            int id, PassengerType type, Lesson lesson, DayTheme theme, NameList names, RunState state, GameRules rules, DeskCosts costs)
        {
            DeskContext context = state.Desk.Context;
            for (int attempt = 0; attempt < MostTries; attempt++)
            {
                RandomStream random = state.Rolls.For(RollPurpose.CaseSeed, state.Flow.Day, (id * StreamsPerPerson) + attempt);
                PersonRecord person = CaseBuilder.Build(type, names.Of(id), theme, context.Rulebook, random, rules, lesson).ToRecord(id);
                var bag = new BagContents(person.Bag, rules);
                IReadOnlyList<Tell> tells = Detectors.FindTells(Inspection.Of(person, bag, context.Rulebook, rules));
                if (Fairness.IsFair(type, tells, context.Tools, costs))
                {
                    state.Desk.RememberTells(id, tells);
                    return person;
                }
            }

            throw new InvalidOperationException("No fair case of type " + type + " came up in " + MostTries + " tries.");
        }
    }
}
