#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Xunit;

namespace Halt.Tests
{
    public class FlowTests
    {
        /// <summary>
        /// The chaos bot in small: random legal commands must always be accepted, never crash and
        /// never leave the player without a move before the run is over.
        /// </summary>
        [Fact]
        public void Random_legal_commands_always_reach_the_end_of_the_run()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                Simulation run = Simulation.StartRun(seed, TestRules.Default());
                RandomStream choice = RandomStream.Create(seed, 99);
                int steps = 0;
                while (run.Observe().Phase != Phase.RunOver)
                {
                    IReadOnlyList<Command> legal = run.LegalCommands();
                    Assert.NotEmpty(legal);
                    Assert.True(run.Execute(legal[choice.Range(0, legal.Count)]).Accepted);
                    Assert.True(++steps < 10000, "The run never ends.");
                }

                Assert.Equal(RunLayout.Days, run.Observe().Day);
                Assert.Empty(run.LegalCommands());
            }
        }

        [Fact]
        public void A_new_day_starts_at_dawn()
        {
            Simulation run = TestRules.AtTheDesk();
            run.Execute(new Halt.Core.Desk.SendTrain());
            TestRules.PlayBoard(run);
            PhaseStarted started = run.Execute(new EndDay()).Events.OfType<PhaseStarted>().Single();
            Assert.Equal(2, started.Day);
            Assert.Equal(Phase.Dawn, started.Phase);
            Assert.Equal(0, run.Observe().Desk.PassengersOnTrain);
        }

        [Fact]
        public void The_run_starts_with_values_1_to_6_in_five_suits()
        {
            IReadOnlyList<Flap> pool = Simulation.StartRun(1, TestRules.Default()).Observe().Flaps.Pool;
            Assert.Equal(30, pool.Distinct().Count());
            Assert.All(pool, flap => Assert.InRange(flap.Value, 1, 6));
            Assert.DoesNotContain(Flap.Soot, pool);
        }
    }
}
