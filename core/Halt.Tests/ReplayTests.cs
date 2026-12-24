#nullable enable
using Halt.Core;
using Halt.Core.Commands;
using Xunit;

namespace Halt.Tests
{
    public class ReplayTests
    {
        [Fact]
        public void The_fixed_run_gives_the_known_hash() =>
            Assert.Equal(ReplayCheck.ExpectedHash.ToString("x16"), ReplayCheck.Run().ToString("x16"));

        [Fact]
        public void The_same_seed_and_commands_match_after_every_step()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                Simulation first = Simulation.StartRun(seed, TestRules.Default());
                Simulation second = Simulation.StartRun(seed, TestRules.Default());
                for (int step = 0; step < 6; step++)
                {
                    Assert.Equal(first.StateHash(), second.StateHash());
                    first.Execute(new CallNextPassenger());
                    second.Execute(new CallNextPassenger());
                }
            }
        }

        [Fact]
        public void Different_seeds_bring_different_passengers() =>
            Assert.NotEqual(
                Simulation.StartRun(1, TestRules.Default()).State.Train.CaseSeeds,
                Simulation.StartRun(2, TestRules.Default()).State.Train.CaseSeeds);

        [Fact]
        public void A_snapshot_restores_the_exact_state()
        {
            Simulation run = Simulation.StartRun(5, TestRules.Default());
            run.Execute(new CallNextPassenger());
            Simulation copy = Simulation.FromSnapshot(run.TakeSnapshot(), TestRules.Default());
            Assert.Equal(run.StateHash(), copy.StateHash());
            run.Execute(new CallNextPassenger());
            copy.Execute(new CallNextPassenger());
            Assert.Equal(run.StateHash(), copy.StateHash());
        }
    }
}
