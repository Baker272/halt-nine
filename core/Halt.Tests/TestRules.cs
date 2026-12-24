#nullable enable
using Halt.Core.Rules;

namespace Halt.Tests
{
    internal static class TestRules
    {
        public static GameRules Default() => With(11, 2, 1);

        public static GameRules With(int pressurePerPassenger, int callCost, ulong contentHash) =>
            new GameRules(new DeskRules(pressurePerPassenger, callCost, new[] { 4, 5, 5, 6, 6, 6 }), contentHash);
    }
}
