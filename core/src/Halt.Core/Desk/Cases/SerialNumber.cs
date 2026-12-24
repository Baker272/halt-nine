#nullable enable
using Halt.Core.Randomness;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Passport numbers. The digits of a real one add up to a multiple that its region chose.</summary>
    internal static class SerialNumber
    {
        private const int Lowest = 100000;
        private const int Highest = 999999;

        public static bool IsReal(int serial, int multiple)
        {
            int sum = 0;
            for (int rest = serial; rest > 0; rest /= 10)
            {
                sum += rest % 10;
            }

            return sum % multiple == 0;
        }

        public static int Roll(int multiple, bool isReal, RandomStream random)
        {
            int serial;
            do
            {
                serial = random.Range(Lowest, Highest + 1);
            }
            while (IsReal(serial, multiple) != isReal);

            return serial;
        }
    }
}
