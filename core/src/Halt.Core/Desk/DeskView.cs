#nullable enable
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
            Costs = new DeskCosts(
                DeskArea.CostOf(DeskTool.Call, state, rules),
                DeskArea.CostOf(DeskTool.Scale, state, rules),
                DeskArea.CostOf(DeskTool.Bag, state, rules),
                DeskArea.CostOf(DeskTool.XRay, state, rules),
                DeskArea.CostOf(DeskTool.PryBar, state, rules),
                DeskArea.CostOf(DeskTool.Question, state, rules));
            Rulebook = desk.Context.Rulebook;
            Passenger = desk.Knowledge == null ? null : new PassengerView(desk.Current, desk.Knowledge, desk.PassengersCalled, desk.Bag(rules));
            Results = desk.Results.ToArray();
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

        /// <summary>How today's cases ended, until the next Dawn.</summary>
        public IReadOnlyList<CaseResult> Results { get; }
    }
}
