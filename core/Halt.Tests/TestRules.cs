#nullable enable
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Tests
{
    internal static class TestRules
    {
        /// <summary>Everyone is clean, so a test can say what a stamp is worth.</summary>
        public static GameRules Default() => With(11, 2, 1);

        public static GameRules With(int pressurePerPassenger, int callCost, ulong contentHash) =>
            FixedRules.Create(pressurePerPassenger, callCost, contentHash, new PassengerShares(1, 0, 0, 0));

        /// <summary>All types of passengers, equally often.</summary>
        public static GameRules Mixed() => FixedRules.Create();

        public static BoardRules Board() => Default().Board;

        /// <summary>A run with the first train at the platform.</summary>
        public static Simulation AtTheDesk(ulong seed = 9) => AtTheDesk(seed, Default());

        /// <summary>Calls the next passenger and stamps them.</summary>
        public static CaseResult Process(Simulation run, Verdict verdict = Verdict.Pass)
        {
            run.Execute(new CallNextPassenger());
            return run.Execute(new Stamp(verdict)).Events.OfType<PassengerStamped>().Single().Result;
        }

        /// <summary>Plays today's pulls without pins or re-flips and leaves the Board.</summary>
        public static void PlayBoard(Simulation run)
        {
            while (run.Observe().Board.Stage == BoardStage.Pinning)
            {
                run.Execute(new PullLever());
                run.Execute(new ScoreBoard());
            }

            run.Execute(new LeaveBoard());
        }

        public static Simulation AtTheDesk(ulong seed, GameRules rules)
        {
            Simulation run = Simulation.StartRun(seed, rules);
            run.Execute(new OpenPlatform());
            return run;
        }
    }
}
