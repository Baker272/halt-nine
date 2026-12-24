#nullable enable
using Halt.Core.Events;

namespace Halt.Core.Flow
{
    public sealed class PhaseStarted : GameEvent
    {
        public PhaseStarted(int day, Phase phase)
        {
            Day = day;
            Phase = phase;
        }

        public int Day { get; }

        public Phase Phase { get; }
    }
}
