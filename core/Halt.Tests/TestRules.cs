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
                new MaterialTable(Array.Empty<VoxelMaterial>()),
                Array.Empty<ModelDefinition>(),
                Array.Empty<SealDefinition>(),
                contentHash);

        /// <summary>A run with the first train at the platform.</summary>
        public static Simulation AtTheDesk(ulong seed = 9) => AtTheDesk(seed, Default());

        public static Simulation AtTheDesk(ulong seed, GameRules rules)
        {
            Simulation run = Simulation.StartRun(seed, rules);
            run.Execute(new OpenPlatform());
            return run;
        }
    }
}
