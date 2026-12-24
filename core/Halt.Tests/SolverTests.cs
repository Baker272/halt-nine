#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Bots.Solver;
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
            // The solver knows what was wrong, so its list and the result must hold the same tells.
            foreach (SolvedCase solved in _audit.Thorough.Where(c => c.Findings.Count > 0))
            {
                Assert.All(solved.Findings, f => Assert.Contains(solved.Result.Tells, t => FairnessAudit.Proves(f, t)));
            }
        }

        [Fact]
        public void The_solver_never_uses_more_than_the_train_has()
        {
            Assert.All(_audit.Sensible, c => Assert.InRange(c.Spent, 2, 11));
        }
    }
}
