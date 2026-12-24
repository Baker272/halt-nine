#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core
{
    /// <summary>
    /// The whole game without a screen. Commands go in, events come out. The same seed, rules
    /// and commands give the same state on every platform.
    /// </summary>
    public sealed class Simulation
    {
        /// <summary>
        /// Raise this whenever a code change makes the same commands lead to a different state.
        /// The replay check fails until it is raised, and saves use it to know what to expect.
        /// </summary>
        public const int RulesVersion = 1;

        private readonly GameRules _rules;
        private bool _broken;

        private Simulation(RunState state, GameRules rules)
        {
            State = state;
            _rules = rules;
        }

        public RunState State { get; }

        public static Simulation StartRun(ulong seed, GameRules rules) =>
            new Simulation(RunState.New(seed, rules), rules);

        public static Simulation FromSnapshot(byte[] snapshot, GameRules rules)
        {
            var reader = new StateReader(snapshot);
            RunState state = RunState.Read(reader);
            reader.ExpectEnd();
            return new Simulation(state, rules);
        }

        public CommandResult Execute(Command command)
        {
            RequireWhole();

            // Stays set if a rule throws halfway, so a half-changed run can be neither played nor saved.
            _broken = true;
            var events = new List<GameEvent>();
            Rejection rejection = Apply(command, events);
            if (rejection != Rejection.None && events.Count > 0)
            {
                throw new InvalidOperationException("A rejected command must not produce events.");
            }

            _broken = false;
            return new CommandResult(rejection, events.AsReadOnly());
        }

        public byte[] TakeSnapshot()
        {
            RequireWhole();
            var writer = new StateWriter();
            State.Write(writer);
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

        private Rejection Apply(Command command, List<GameEvent> events)
        {
            switch (command)
            {
                case CallNextPassenger _:
                    return TrainRules.CallNextPassenger(State, _rules.Desk, events);
                default:
                    throw new ArgumentException("No rule handles this command.", nameof(command));
            }
        }
    }
}
