#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class ReplayTests
    {
        [Fact]
        public void The_fixed_run_gives_the_known_hash() =>
            Assert.Equal(ReplayCheck.ExpectedHash.ToString("x16"), ReplayCheck.Run().ToString("x16"));

        /// <summary>
        /// One line per rules version. A changed answer needs a new version, a new line here and
        /// the new number in ReplayCheck.
        /// </summary>
        [Fact]
        public void The_known_hash_belongs_to_this_rules_version()
        {
            var known = new Dictionary<int, ulong>
            {
                [20] = 0xf9375e1c4990e5f2UL,
                [21] = 0x5a7fa53ed85575daUL,
                [22] = 0x4dee09cd3b669345UL,
                [23] = 0x4dee09cd3b669345UL,
                [24] = 0x837702b786f55b12UL,
                [25] = 0xabb714fcddcc9356UL,
            };
            Assert.Equal(ReplayCheck.ExpectedHash, known[Simulation.RulesVersion]);
        }

        [Fact]
        public void A_rule_that_fails_halfway_stops_the_run()
        {
            // A world without purposes stands in for a bug that throws after the phase has changed.
            GameRules good = TestRules.Default();
            WorldDefinition world = good.World;
            var empty = new WorldDefinition(world.Regions, world.Places, new Purpose[0], world.People, world.Goods, world.Themes);
            var broken = new GameRules(good.Desk, empty, good.Board, good.Materials, good.Models, good.Seals, good.ContentHash);
            Simulation run = Simulation.StartRun(1, broken);
            Assert.Throws<ArgumentOutOfRangeException>(() => run.Execute(new OpenPlatform()));
            Assert.Throws<InvalidOperationException>(() => run.Execute(new OpenPlatform()));
            Assert.Throws<InvalidOperationException>(() => run.TakeSnapshot());
        }

        [Fact]
        public void The_same_seed_and_commands_match_after_every_step()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                Simulation first = TestRules.AtTheDesk(seed);
                Simulation second = TestRules.AtTheDesk(seed);
                for (int step = 0; step < 4; step++)
                {
                    Assert.Equal(first.StateHash(), second.StateHash());
                    TestRules.Process(first);
                    TestRules.Process(second);
                }
            }
        }

        [Fact]
        public void Different_seeds_bring_different_passengers() =>
            Assert.NotEqual(
                new Rolls(1).For(RollPurpose.CaseSeed, 1, 0).NextULong(),
                new Rolls(2).For(RollPurpose.CaseSeed, 1, 0).NextULong());

        [Fact]
        public void A_snapshot_restores_the_exact_state()
        {
            Simulation run = TestRules.AtTheDesk(5);
            run.Execute(new CallNextPassenger());
            Simulation copy = Simulation.FromSnapshot(run.TakeSnapshot(), TestRules.Default());
            Assert.Equal(run.StateHash(), copy.StateHash());
            run.Execute(new Stamp(Verdict.Pass));
            copy.Execute(new Stamp(Verdict.Pass));
            Assert.Equal(run.StateHash(), copy.StateHash());
        }
    }
}
