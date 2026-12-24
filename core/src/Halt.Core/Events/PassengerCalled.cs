#nullable enable
namespace Halt.Core.Events
{
    public sealed class PassengerCalled : GameEvent
    {
        public PassengerCalled(int number, ulong caseSeed, int pressureSpent, int pressureLeft)
        {
            Number = number;
            CaseSeed = caseSeed;
            PressureSpent = pressureSpent;
            PressureLeft = pressureLeft;
        }

        /// <summary>1 for the first passenger on this train.</summary>
        public int Number { get; }

        public ulong CaseSeed { get; }

        public int PressureSpent { get; }

        public int PressureLeft { get; }
    }
}
