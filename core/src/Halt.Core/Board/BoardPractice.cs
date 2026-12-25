#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Board
{
    /// <summary>Starts a run right at the Board with chosen Evidence and seals. For balance reports and for trying out scenes.</summary>
    public static class BoardPractice
    {
        /// <param name="pressure">What the desk left over, to pay for re-flips.</param>
        /// <exception cref="DataFormatException">A seal does not exist or some Evidence is Soot.</exception>
        public static Simulation Start(ulong seed, int day, IReadOnlyList<string> sealIds, IReadOnlyList<Flap> evidence, GameRules rules, int pressure = 0)
        {
            if (day < 1 || day > RunLayout.Days)
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            RunState state = RunState.New(seed);
            state.Flow.Day = day;
            state.Flow.Phase = Phase.Train;
            state.Board.Rack.AddRange(sealIds);
            state.Flaps.Evidence.AddRange(evidence);
            state.Desk.Pressure = pressure;
            FlowArea.FinishPhase(state, rules, new List<GameEvent>());

            // Going through a snapshot checks the parts like any loaded run.
            var writer = new StateWriter();
            state.Write(writer);
            return Simulation.FromSnapshot(writer.ToArray(), rules);
        }
    }
}
