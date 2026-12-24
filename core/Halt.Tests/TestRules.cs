#nullable enable
using System;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Voxels;

namespace Halt.Tests
{
    internal static class TestRules
    {
        public static GameRules Default() => With(11, 2, 1);

        public static GameRules With(int pressurePerPassenger, int callCost, ulong contentHash) =>
            new GameRules(
                new DeskRules(pressurePerPassenger, callCost, new[] { 4, 5, 5, 6, 6, 6 }),
                Board(),
                new MaterialTable(Array.Empty<VoxelMaterial>()),
                Array.Empty<ModelDefinition>(),
                Array.Empty<SealDefinition>(),
                contentHash);

        public static BoardRules Board() =>
            new BoardRules(
                3,
                2,
                3,
                2,
                3,
                5,
                new[] { 800, 3600, 13000, 42000, 95000, 160000 },
                new[] { 1000, 1400, 2000 },
                new[]
                {
                    new PatternValue(10, 1), new PatternValue(30, 3), new PatternValue(60, 6), new PatternValue(10, 1),
                    new PatternValue(15, 2), new PatternValue(30, 2), new PatternValue(40, 4),
                });

        /// <summary>A run with the first train at the platform.</summary>
        public static Simulation AtTheDesk(ulong seed = 9) => AtTheDesk(seed, Default());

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
