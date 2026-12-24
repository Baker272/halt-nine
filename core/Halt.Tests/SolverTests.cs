#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Bots.Solver;
using Halt.Core;
using Halt.Core.Desk.Cases;
using Xunit;

namespace Halt.Tests
{
    /// <summary>Ten thousand cases, played once and then held against each point of the Fairness Contract (Master 5.5).</summary>
    public class SolverTests : IClassFixture<SolverTests.ManyCases>
    {
        private readonly FairnessAudit _audit;

        public SolverTests(ManyCases cases)
        {
            _audit = cases.Audit;
        }

        public sealed class ManyCases
        {
            public FairnessAudit Audit { get; } = FairnessAudit.Run(RealContent.Rules, 10_000);
        }

        [Theory]
        [InlineData(2, "every guilty case has two independent tells")]
        [InlineData(3, "the first tell costs 4 Pressure or less")]
        [InlineData(4, "clean cases have no tells")]
        [InlineData(5, "the rulebook has every rule that is needed")]
        [InlineData(6, "a right citation is shown as found")]
        [InlineData(7, "the solver settles every case")]
        public void The_contract_holds(int point, string rule)
        {
            List<Disagreement> broken = _audit.Disagreements.Where(d => d.Point == point).ToList();
            Assert.True(broken.Count == 0, broken.Count + " cases break the rule that " + rule + ":\n" + string.Join("\n", broken.Take(20)));
        }

        [Fact]
        public void The_solver_settles_every_first_day_of_a_first_run()
        {
            FairnessAudit first = FairnessAudit.RunFirstDays(RealContent.Rules, 1_000);
            Assert.Equal(4_000, first.Sensible.Count);
            Assert.True(first.Disagreements.Count == 0, string.Join("\n", first.Disagreements.Take(20)));
        }

        [Fact]
        public void Every_kind_of_passenger_and_tell_was_there()
        {
            Assert.True(_audit.Sensible.Count >= 10_000);
            foreach (PassengerType type in Enum.GetValues<PassengerType>())
            {
                Assert.Contains(_audit.Thorough, c => c.Result.Type == type);
            }

            var seen = new HashSet<TellKind>(_audit.Thorough.SelectMany(c => c.Result.Tells).Select(t => t.Kind));
            Assert.Equal(Enum.GetValues<TellKind>(), seen.OrderBy(k => k));
        }

        [Fact]
        public void A_wrong_stamp_shows_everything_that_was_missed()
        {
            for (ulong seed = 0; seed < 6; seed++)
            {
                IReadOnlyList<SolvedCase> solved = new CaseSolver(new Catalogue(RealContent.Rules), Care.Thorough).PlayTrain(TestRules.AtTheDesk(seed, RealContent.Rules));
                Simulation careless = TestRules.AtTheDesk(seed, RealContent.Rules);
                foreach (SolvedCase right in solved)
                {
                    CaseResult wrong = TestRules.Process(careless, right.Stamp == Verdict.Pass ? Verdict.Refuse : Verdict.Pass);
                    Assert.False(wrong.WasRight);
                    Assert.All(wrong.Tells, t => Assert.False(t.WasFound));
                    Assert.Equal(right.Result.Tells.Select(t => (t.Kind, t.Fact.Ref)), wrong.Tells.Select(t => (t.Kind, t.Fact.Ref)));
                    Assert.All(right.Findings, f => Assert.Contains(wrong.Tells, t => FairnessAudit.Proves(f, t)));
                }
            }
        }

        /// <summary>
        /// A gap of 20% means that the best limit on what the scale says sorts honest and careful people of one
        /// bag model right in 60 of 100 tries, where a coin gets 50.
        /// </summary>
        [Fact]
        public void A_careful_smugglers_bag_weighs_and_leans_like_an_honest_one()
        {
            IReadOnlyList<BagSpread> bags = BagSpread.Of(_audit.Thorough);
            Assert.All(bags, b => Assert.NotEmpty(b.Rows));
            Assert.All(bags.SelectMany(b => b.Rows.Select(r => (b.BagModelId, r.Name, r.Gap))), r => Assert.InRange(r.Gap, 0, 0.2));
        }

        [Fact]
        public void A_careful_smuggler_picks_a_bag_like_anyone_else()
        {
            // With about 800 careful smugglers a share is good to about 5 points either way.
            Assert.All(BagSpread.Of(_audit.Thorough), b => Assert.InRange(b.ShareOfCareful - b.ShareOfHonest, -0.08, 0.08));
        }

        [Fact]
        public void The_solver_never_uses_more_than_the_train_has()
        {
            Assert.All(_audit.Sensible, c => Assert.InRange(c.Spent, 2, 11));
        }
    }
}
