#nullable enable
using System.Collections.Generic;
using Halt.Core.Events;

namespace Halt.Core
{
    public sealed class CommandResult
    {
        internal CommandResult(Rejection rejection, IReadOnlyList<GameEvent> events)
        {
            Rejection = rejection;
            Events = events;
        }

        public bool Accepted => Rejection == Rejection.None;

        public Rejection Rejection { get; }

        /// <summary>What happened, in order. Empty when the command was rejected.</summary>
        public IReadOnlyList<GameEvent> Events { get; }
    }
}
