#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Flow
{
    /// <summary>Moves the run from phase to phase and from day to day.</summary>
    internal sealed class FlowArea : Area
    {
        public override AreaId Id => AreaId.Flow;

        public override Rejection Check(RunState state, GameRules rules, Command command) =>
            state.Flow.Phase == PhaseFor(command) ? Rejection.None : Rejection.NotInThisPhase;

        public override void Apply(RunState state, GameRules rules, Command command, List<GameEvent> events)
        {
            if (command is EndDay && state.Flow.Day < RunLayout.Days)
            {
                state.Flow.Day++;
                Start(Phase.Dawn, state, rules, events);
                return;
            }

            FinishPhase(state, rules, events);
        }

        public override void AddLegal(RunState state, GameRules rules, List<Command> legal)
        {
            switch (state.Flow.Phase)
            {
                case Phase.Dawn:
                    legal.Add(new OpenPlatform());
                    break;
                case Phase.DayOver:
                    legal.Add(new EndDay());
                    break;
            }
        }

        public override Command ReadCommand(ushort number, StateReader reader) => number switch
        {
            OpenPlatform.StoredNumber => new OpenPlatform(),
            EndDay.StoredNumber => new EndDay(),
            _ => throw new DataFormatException("Unknown command number " + number + "."),
        };

        /// <summary>Begins the first Dawn, so that every area hears about it like about any other.</summary>
        public static void StartRun(RunState state, GameRules rules) => Start(Phase.Dawn, state, rules, new List<GameEvent>());

        /// <summary>Other areas call this when their phase is done.</summary>
        public static void FinishPhase(RunState state, GameRules rules, List<GameEvent> events) =>
            Start(PhaseAfter(state.Flow.Phase), state, rules, events);

        // Dusk and Night go between Board and DayOver later.
        private static Phase PhaseAfter(Phase phase) => phase switch
        {
            Phase.Dawn => Phase.Train,
            Phase.Train => Phase.Board,
            Phase.Board => Phase.DayOver,
            Phase.DayOver => Phase.RunOver,
            _ => throw new InvalidOperationException("Nothing follows " + phase + "."),
        };

        private static Phase PhaseFor(Command command) => command switch
        {
            OpenPlatform _ => Phase.Dawn,
            EndDay _ => Phase.DayOver,
            _ => throw new ArgumentException("This area does not know the command.", nameof(command)),
        };

        private static void Start(Phase phase, RunState state, GameRules rules, List<GameEvent> events)
        {
            state.Flow.Phase = phase;
            events.Add(new PhaseStarted(state.Flow.Day, phase));
            foreach (Area area in AreaList.All)
            {
                area.PhaseStarted(phase, state, rules, events);
            }
        }
    }
}
