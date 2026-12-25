#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Desk
{
    /// <summary>What the player can see at the desk. It never holds anything they have not found out.</summary>
    public sealed class DeskView
    {
        internal DeskView(RunState state, GameRules rules)
        {
            DeskState desk = state.Desk;
            PassengersOnTrain = desk.Train.Count;
            PassengersCalled = desk.PassengersCalled;
            Pressure = desk.Pressure;
            Costs = DeskArea.CostsNow(state, rules);
            Rulebook = desk.Context.Rulebook;
            Passenger = desk.Knowledge == null
                ? null
                : new PassengerView(desk.Current, desk.Knowledge, desk.PassengersCalled, desk.Bag(rules), MentionsTheme(state, rules), DeskArea.WasCounted(state));
            MissesTheLast = ConductorsCount.MissesTheLast(state);
            Tally = desk.Tally(rules, MissesTheLast);
            Stamps = Array.ConvertAll(DeskArea.Verdicts, verdict => new StampView(verdict, rules.Desk.IsInUse(verdict)));
            Results = desk.Results.ToArray();
            ClosedCases = desk.ClosedCases(rules);
        }

        private static bool MentionsTheme(RunState state, GameRules rules)
        {
            int day = state.Flow.Day;
            return ThemeOfDay.Of(day, state.Rolls, rules.World.Themes) != null &&
                ThemeOfDay.Mentions(state.Desk.PassengersCalled - 1, rules.Desk.PassengersOnDay(day), day, state.Rolls);
        }

        public int PassengersOnTrain { get; }

        public int PassengersCalled { get; }

        public int Pressure { get; }

        /// <summary>What each action costs right now.</summary>
        public DeskCosts Costs { get; }

        /// <summary>Every rule that counts today, from Dawn on. The line at place n has the reference Rulebook[n].</summary>
        public IReadOnlyList<Fact> Rulebook { get; }

        /// <summary>Null when nobody stands at the desk.</summary>
        public PassengerView? Passenger { get; }

        /// <summary>All five, always in the same order. Not every one of them is in use.</summary>
        public IReadOnlyList<StampView> Stamps { get; }

        /// <summary>True when today's last passenger gets on after the conductor's count. Known from Dawn on.</summary>
        public bool MissesTheLast { get; }

        /// <summary>How many passengers have something wrong, by kind. Null from Dawn until the train arrives.</summary>
        public TallyView? Tally { get; }

        /// <summary>How today's cases ended, until the next Dawn.</summary>
        public IReadOnlyList<CaseResult> Results { get; }

        /// <summary>
        /// What was really in those cases, for the ones that may be shown. Look one up by the person of
        /// its result, because not every result has to have one. Nobody still at the desk or on the
        /// train is ever in here.
        /// </summary>
        public IReadOnlyList<ClosedCaseView> ClosedCases { get; }
    }
}
