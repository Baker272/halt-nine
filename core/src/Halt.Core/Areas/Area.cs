#nullable enable
using System.Collections.Generic;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Modifiers;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;

namespace Halt.Core.Areas
{
    /// <summary>
    /// One part of the rules with its own commands and its own part of the state. An area changes
    /// only its own state. It may read the others.
    /// </summary>
    internal abstract class Area
    {
        public abstract AreaId Id { get; }

        /// <summary>Says whether the command is allowed right now. Must not change anything.</summary>
        public abstract Rejection Check(RunState state, GameRules rules, Command command);

        /// <summary>Carries out a command that <see cref="Check"/> allowed. It cannot refuse any more.</summary>
        public abstract void Apply(RunState state, GameRules rules, Command command, List<GameEvent> events);

        /// <summary>
        /// Adds commands that are allowed right now. When there are too many to list, add at least
        /// one of every kind that is allowed. Bots, greyed-out buttons and the stuck check use this.
        /// </summary>
        public abstract void AddLegal(RunState state, GameRules rules, List<Command> legal);

        /// <summary>Reads the fields of one of this area's commands.</summary>
        /// <exception cref="DataFormatException">The number is unknown.</exception>
        public abstract Command ReadCommand(ushort number, StateReader reader);

        /// <summary>
        /// Checks a loaded state against the content of this build. Every content id in the state
        /// must still exist, because a missing one would otherwise fail in the middle of a command.
        /// </summary>
        /// <exception cref="DataFormatException">The state needs something that is gone.</exception>
        public virtual void CheckLoaded(RunState state, GameRules rules)
        {
        }

        /// <summary>Called for every area each time a phase starts, in area order.</summary>
        public virtual void PhaseStarted(Phase phase, RunState state, GameRules rules, List<GameEvent> events)
        {
        }

        /// <summary>Adds whatever this area does to a number that another area asks about.</summary>
        public virtual void AddModifiers(Query query, RunState state, GameRules rules, List<Modifier> modifiers)
        {
        }
    }
}
