#nullable enable
namespace Halt.Core.Desk
{
    /// <summary>What the player can see at the desk. It never holds anything they have not found out.</summary>
    public sealed class DeskView
    {
        internal DeskView(DeskState desk)
        {
            PassengersOnTrain = desk.CaseSeeds.Length;
            PassengersCalled = desk.PassengersCalled;
            Pressure = desk.Pressure;
        }

        public int PassengersOnTrain { get; }

        public int PassengersCalled { get; }

        public int Pressure { get; }
    }
}
