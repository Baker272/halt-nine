#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core
{
    /// <summary>
    /// The whole game without a screen. Commands go in, events come out. The same seed, options,
    /// rules and commands give the same state on every platform.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>
        /// Raise this whenever a code change makes the same commands lead to a different state.
        /// The replay check fails until it is raised.
        /// </summary>
        public const int RulesVersion = 23;

        private readonly GameRules _rules;
        private readonly RunState _state;
        private bool _broken;

        private Simulation(RunState state, GameRules rules)
        {
            _state = state;
            _rules = rules;
        }

        /// <param name="options">Null for a run like any other.</param>
        public static Simulation StartRun(ulong seed, GameRules rules, RunOptions? options = null)
        {
            RunState state = RunState.New(seed, options);
            FlowArea.StartRun(state, rules);
            return new Simulation(state, rules);
        }

        /// <exception cref="DataFormatException">The snapshot is damaged or needs content that is gone.</exception>
        public static Simulation FromSnapshot(byte[] snapshot, GameRules rules)
        {
            RunState state = RunState.Read(new StateReader(snapshot));
            foreach (Area area in AreaList.All)
            {
                area.CheckLoaded(state, rules);
            }

            return new Simulation(state, rules);
        }

        public CommandResult Execute(Command command)
        {
            RequireWhole();
            Area area = AreaList.Of(command);
            Rejection rejection = area.Check(_state, _rules, command);
            if (rejection != Rejection.None)
            {
                return new CommandResult(rejection, Array.Empty<GameEvent>());
            }

            // Stays set if a rule throws halfway, so a half-changed run can be neither played nor saved.
            _broken = true;
            var events = new List<GameEvent>();
            area.Apply(_state, _rules, command, events);
            _broken = false;
            return new CommandResult(Rejection.None, events.AsReadOnly());
        }

        public Observation Observe()
        {
            RequireWhole();
            return new Observation(_state, _rules);
        }

        /// <summary>
        /// Commands that are allowed right now, with at least one of every kind that is. Empty only
        /// when the run is over.
        /// </summary>
        public IReadOnlyList<Command> LegalCommands()
        {
            RequireWhole();
            var legal = new List<Command>();
            foreach (Area area in AreaList.All)
            {
                area.AddLegal(_state, _rules, legal);
            }

            return legal;
        }

        public byte[] TakeSnapshot()
        {
            RequireWhole();
            var writer = new StateWriter();
            _state.Write(writer);
            return writer.ToArray();
        }

        public ulong StateHash() => Hash64.Of(TakeSnapshot());

        private void RequireWhole()
        {
            if (_broken)
            {
                throw new InvalidOperationException("A rule failed halfway. Load the last save.");
            }
        }
    }
}
