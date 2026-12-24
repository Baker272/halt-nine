#nullable enable
using Halt.Core.Events;

namespace Halt.Core.Desk
{
    public sealed class PassengerCalled : GameEvent
    {
        public PassengerCalled(int number, int pressureSpent, int pressureLeft)
        {
            Number = number;
            PressureSpent = pressureSpent;
            PressureLeft = pressureLeft;
        }

        /// <summary>1 for the first passenger on this train.</summary>
        public int Number { get; }

        public int PressureSpent { get; }

        public int PressureLeft { get; }
    }

    public sealed class TrainLeft : GameEvent
    {
        public TrainLeft(int unprocessed)
        {
            Unprocessed = unprocessed;
        }

        /// <summary>How many passengers nobody checked.</summary>
        public int Unprocessed { get; }
    }
}
