#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Bots.Board;
using Halt.Bots.Solver;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Xunit;

namespace Halt.Tests
{
    /// <summary>What the end of a day says about the day.</summary>
    public class DayEndTests
    {
        private const int Runs = 12;
        private const int DaysPerRun = 6;

        private static readonly GameText Text = PlayedText.Text;

        /// <summary>Days of somebody who finds everything and pins three of a suit. They miss a Duty now and then.</summary>
        private static readonly Lazy<IReadOnlyList<Observation>> Evenings = new Lazy<IReadOnlyList<Observation>>(
            () => Enumerable.Range(0, Runs).AsParallel().AsOrdered().SelectMany(seed => Play((ulong)seed)).ToList());

        [Fact]
        public void The_best_pull_names_the_evidence_that_did_the_most()
        {
            int carried = 0;
            foreach (Observation now in Evenings.Value)
            {
                BestPullView best = now.DayEnd!.BestPull!;
                Assert.Equal(now.Board.Results.Max(r => r.Sheet.Total.Value), best.Result.Sheet.Total.Value);
                Assert.Equal(now.Board.Results[best.Number - 1].Sheet.Total, best.Result.Sheet.Total);
                Assert.Equal(best.Result.Cells.Count(c => c.IsPinned), best.Evidence.Count);
                foreach (PinnedEvidence pin in best.Evidence)
                {
                    CellFlap[] without = best.Result.Cells.ToArray();
                    without[pin.Cell] = new CellFlap(null, false);
                    var context = new ScoreContext(RealContent.Rules.Board, best.Number);
                    Assert.Equal(Scoring.Score(without, now.Board.Rack, context).Total, pin.ScoreWithout);
                    Assert.True(pin.Added <= best.Evidence[0].Added);

                    // A flap keeps its value on the Board, or gets the bonus for its true suit.
                    int bonus = RealContent.Rules.Board.TrueSuitBonus;
                    Assert.Contains(now.Desk.Results, result => result.PersonId == pin.From!.PersonId);
                    Assert.Contains(pin.From!.Flaps, f => f.Value == pin.Flap.Value || (f.Suit == pin.Flap.Suit && f.Value + bonus == pin.Flap.Value));
                    Assert.True(pin.Tell == null || (pin.Tell.WasFound && pin.From.Tells.Contains(pin.Tell)));
                }

                carried += best.Carrier != null ? 1 : 0;
            }

            Assert.True(carried > Evenings.Value.Count / 2);
        }

        [Fact]
        public void No_case_carries_more_pins_than_it_paid_flaps()
        {
            foreach (Observation now in Evenings.Value)
            {
                Assert.All(
                    now.DayEnd!.BestPull!.Evidence.GroupBy(pin => pin.From!.PersonId),
                    pins => Assert.True(pins.Count() <= pins.First().From!.Flaps.Count));
            }
        }

        [Fact]
        public void Exhibits_are_counted_with_what_their_pins_brought_in()
        {
            int usual = RealContent.Rules.Board.PinsPerPull;
            var brought = new List<long>();
            foreach (Observation now in Evenings.Value)
            {
                ExhibitsView exhibits = now.DayEnd!.Exhibits;
                Assert.Equal(now.Desk.Results.Count(Exhibit.IsEarnedBy), exhibits.Cases.Count);
                Assert.Equal(now.Board.Results.Sum(pull => Math.Max(0, pull.Cells.Count(c => c.IsPinned) - usual)), exhibits.Used);
                Assert.InRange(exhibits.Unused, 0, exhibits.Cases.Count);
                Assert.InRange(exhibits.Added, 0, exhibits.Used == 0 ? 0 : now.Board.Total.Value);
                Assert.Equal(exhibits.Cases.Count > 0, Text.WhatMattered(now).Any(moment => moment.Kind == DayMomentKind.Exhibits));
                brought.Add(exhibits.Added);
            }

            Assert.Contains(brought, added => added > 0);
        }

        [Fact]
        public void A_missed_duty_says_what_it_does_and_a_met_one_does_not()
        {
            foreach (Observation now in Evenings.Value)
            {
                Assert.Equal(!now.Board.DutyMet, now.DayEnd!.DutyMissedBy > 0);
                Assert.Equal(Math.Max(0, now.Board.Duty - now.Board.Total.Value), now.DayEnd.DutyMissedBy);
                Assert.Equal(!now.Board.DutyMet, Text.DayEnd(now).Any(line => line.ToString().StartsWith("Nothing is owed", StringComparison.Ordinal)));
            }

            Assert.Contains(Evenings.Value, now => !now.Board.DutyMet);
        }

        [Fact]
        public void Every_way_a_day_can_go_has_its_words()
        {
            Assert.All(Evenings.Value, now => Assert.All(Text.WhatMattered(now), moment =>
            {
                Assert.InRange(moment.Lines.Count, 1, 3);
                Assert.All(moment.Lines, line => Assert.InRange(line.ToString().Length, 10, 120));
            }));

            // Somebody who pins nothing.
            Simulation run = TestRules.AtTheDesk(4, RealContent.Rules);
            Assert.Null(run.Observe().DayEnd);
            Assert.Empty(Text.WhatMattered(run.Observe()));
            run.Execute(new SendTrain());
            TestRules.PlayBoard(run);
            Assert.Equal("No Evidence was pinned to it. The pool was on its own.", Assert.Single(Text.WhatMattered(run.Observe())).Lines[1].ToString());
        }

        private static IEnumerable<Observation> Play(ulong seed)
        {
            var solver = new CaseSolver(new Catalogue(RealContent.Rules), Care.WithTally);
            Simulation run = Simulation.StartRun(seed, RealContent.Rules);
            for (int day = 0; day < DaysPerRun; day++)
            {
                run.Execute(new OpenPlatform());
                solver.PlayTrain(run);
                run.Execute(new SendTrain());
                new CasualBot(seed).Play(run);
                if (run.Observe().Phase == Phase.Board)
                {
                    run.Execute(new LeaveBoard());
                }

                // The view has to survive being killed: it follows from what is stored.
                Observation now = run.Observe();
                Observation loaded = Simulation.FromSnapshot(run.TakeSnapshot(), RealContent.Rules).Observe();
                Assert.Equal(Words(now), Words(loaded));
                yield return now;
                run.Execute(new EndDay());
            }
        }

        private static string[] Words(Observation now) =>
            Text.WhatMattered(now).SelectMany(moment => moment.Lines).Select(line => line.ToString()).ToArray();
    }
}
