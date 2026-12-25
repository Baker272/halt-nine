#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    /// <summary>The first day of a player's very first run has a cast (decision 89). No other day does.</summary>
    public class FirstDayTests
    {
        private const int Runs = 300;

        private static readonly RunOptions FirstRun = new RunOptions(isFirstRun: true);

        private static GameRules Rules => RealContent.Rules;

        [Fact]
        public void An_honest_person_with_two_papers_comes_first()
        {
            foreach (IReadOnlyList<ClosedCaseView> train in FirstTrains())
            {
                ClosedCaseView first = train[0];
                Assert.Equal(PassengerType.Clean, first.Result.Type);
                Assert.Empty(first.Result.Tells);
                Assert.Equal(new[] { DocumentKind.Passport, DocumentKind.TransitCard }, first.Documents.Select(d => d.Kind));

                // Nothing about them looks odd either, such as another hat or used up grace days.
                Assert.True(ValueOf(first, FactField.Expires).Number >= Calendar.DateOfDay(1));
            }
        }

        [Fact]
        public void The_seed_decides_the_order_of_the_other_three()
        {
            var orders = new HashSet<string>();
            for (ulong seed = 0; seed < 100; seed++)
            {
                IReadOnlyList<Lesson> cast = FirstDay.Cast(new Rolls(seed), 4);
                Assert.Equal(Lesson.Honest, cast[0]);
                Assert.Equal(new[] { Lesson.Honest, Lesson.PlainFault, Lesson.HeavyBag, Lesson.Usual }, cast.OrderBy(l => l));
                orders.Add(string.Join(" ", cast));
            }

            Assert.Equal(6, orders.Count);
        }

        [Fact]
        public void One_fault_shows_at_a_glance_and_one_bag_is_too_heavy()
        {
            ulong seed = 0;
            foreach (IReadOnlyList<ClosedCaseView> train in FirstTrains())
            {
                IReadOnlyList<Lesson> cast = FirstDay.Cast(new Rolls(seed++), train.Count);
                ClosedCaseView plain = train[IndexOf(cast, Lesson.PlainFault)];
                Assert.Equal(PassengerType.PaperFault, plain.Result.Type);
                Assert.InRange(plain.Documents.Count, 2, 3);
                Assert.Equal(2, plain.Result.Tells.Count);
                Assert.All(plain.Result.Tells, t => Assert.Contains(t.Kind, new[] { TellKind.Expired, TellKind.WrongSealShape, TellKind.MissingDocument }));
                Assert.Contains(plain.Result.Tells, t => t.Kind != TellKind.WrongSealShape);
                if (plain.Result.Tells.Any(t => t.Kind == TellKind.Expired))
                {
                    Assert.True(ValueOf(plain, FactField.Expires).Number < Calendar.DateOfDay(1) - Calendar.DaysPerYear);
                }

                ClosedCaseView heavy = train[IndexOf(cast, Lesson.HeavyBag)];
                Assert.Equal(PassengerType.Smuggler, heavy.Result.Type);
                Assert.Equal(3, heavy.Documents.Count);
                Assert.Superset(
                    new HashSet<TellKind> { TellKind.WeightMismatch, TellKind.SomethingHidden, TellKind.ForbiddenGoods },
                    heavy.Result.Tells.Select(t => t.Kind).ToHashSet());
                Tell weight = heavy.Result.Tells.Single(t => t.Kind == TellKind.WeightMismatch);
                Assert.True(weight.Fact.Value.Number > weight.Against[0].Value.Number + Rules.Desk.Allowances.Weight);
            }
        }

        [Fact]
        public void Nobody_asks_for_a_slip_or_a_waybill_that_day()
        {
            for (ulong seed = 0; seed < Runs; seed++)
            {
                Simulation run = Simulation.StartRun(seed, Rules, FirstRun);
                Assert.Equal(new[] { DocumentKind.Passport, DocumentKind.TransitCard }, Required(run));
                IReadOnlyList<ClosedCaseView> train = TrainOf(run);
                Assert.All(train, person => Assert.DoesNotContain(person.Documents, d => d.Kind == DocumentKind.MedicalSlip));
            }
        }

        [Fact]
        public void The_first_day_says_how_to_claim_and_no_other_day_does()
        {
            var text = new GameText(PlayedText.Content);
            Assert.True(SaysHow(Simulation.StartRun(1, Rules, FirstRun)));
            Assert.False(SaysHow(Simulation.StartRun(1, Rules)));

            Assert.False(SaysHow(SecondDay(FirstRun)));

            bool SaysHow(Simulation run) => text.Bulletin(run.Observe()).Any(l => l.ToString().StartsWith("Before you stamp, claim", StringComparison.Ordinal));
        }

        [Fact]
        public void The_second_day_is_like_any_other_and_says_what_is_new()
        {
            var text = new GameText(PlayedText.Content);
            Simulation first = SecondDay(FirstRun);
            Simulation other = SecondDay(RunOptions.Default);
            Assert.Equal(other.Observe().Desk.Rulebook.Select(l => l.ToString()), first.Observe().Desk.Rulebook.Select(l => l.ToString()));
            Assert.Contains(DocumentKind.FreightWaybill, Required(first));
            Assert.Contains("From today on everyone needs a freight waybill.", text.Bulletin(first.Observe()).Select(l => l.ToString()));
            Assert.DoesNotContain("From today on everyone needs a freight waybill.", text.Bulletin(other.Observe()).Select(l => l.ToString()));
            Assert.Equal(TrainOf(other).SelectMany(Everything), TrainOf(first).SelectMany(Everything));
        }

        /// <summary>The option is part of the run, so a save made at Dawn still gives the same train.</summary>
        [Fact]
        public void A_saved_first_run_stays_one()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                GameSession played = GameSession.Start(seed, Rules, FirstRun);
                GameSession resumed = GameSession.Resume(SaveCodec.Decode(SaveCodec.Encode(played.ToSave())), Rules);
                Assert.True(resumed.Observe().Options.IsFirstRun);
                foreach (GameSession session in new[] { played, resumed })
                {
                    session.Execute(new OpenPlatform());
                    session.Execute(new CallNextPassenger());
                }

                Assert.Equal(played.StateHash(), resumed.StateHash());
                Assert.True(played.ToSave().ReplayMatches(Rules));
                Assert.NotEqual(played.StateHash(), GameSession.Start(seed, Rules).StateHash());
            }
        }

        /// <summary>Saves from before rules version 16 have no part for the options.</summary>
        [Fact]
        public void A_save_without_options_goes_on_as_an_ordinary_run()
        {
            const int SeedSize = 8;
            const int PartSize = 2 + 4 + 2 + 1;
            byte[] now = Simulation.StartRun(4, Rules).TakeSnapshot();
            byte[] before = now.Take(SeedSize).Concat(now.Skip(SeedSize + PartSize)).ToArray();
            Assert.Equal(now, Simulation.FromSnapshot(before, Rules).TakeSnapshot());
        }

        [Fact]
        public void A_run_is_no_first_run_unless_someone_says_so()
        {
            Assert.False(Simulation.StartRun(1, Rules).Observe().Options.IsFirstRun);
            int honest = Enumerable.Range(0, Runs).Count(seed => TrainOf(Simulation.StartRun((ulong)seed, Rules))[0].Result.Type == PassengerType.Clean);
            Assert.InRange(honest, Runs * 35 / 100, Runs * 55 / 100);
        }

        private static IEnumerable<IReadOnlyList<ClosedCaseView>> FirstTrains()
        {
            for (ulong seed = 0; seed < Runs; seed++)
            {
                yield return TrainOf(Simulation.StartRun(seed, Rules, FirstRun));
            }
        }

        private static IReadOnlyList<ClosedCaseView> TrainOf(Simulation run)
        {
            run.Execute(new OpenPlatform());
            run.Execute(new SendTrain());
            return run.Observe().Desk.ClosedCases;
        }

        /// <summary>Who they are, what their papers say and what they packed where.</summary>
        private static IEnumerable<string> Everything(ClosedCaseView person) => person.Documents.SelectMany(d => d.Facts).Select(f => f.ToString())
            .Concat(person.Bag.Items.Select(i => i.Fact + " " + i.Box.LowX + " " + i.Box.LowY + " " + i.Box.LowZ))
            .Append(person.Result.PersonId + " " + person.Result.Type);

        private static IEnumerable<DocumentKind> Required(Simulation run) => run.Observe().Desk.Rulebook
            .Where(line => line.Ref.Field == FactField.RequiredDocument).Select(line => (DocumentKind)line.Value.Number);

        private static FactValue ValueOf(ClosedCaseView person, FactField field) => person.Documents[0].Facts.Single(f => f.Ref.Field == field).Value;

        private static int IndexOf(IReadOnlyList<Lesson> cast, Lesson lesson) => cast.ToList().IndexOf(lesson);

        private static Simulation SecondDay(RunOptions options)
        {
            Simulation run = Simulation.StartRun(5, PlayedText.Content.Rules, options);
            run.Execute(new OpenPlatform());
            run.Execute(new SendTrain());
            TestRules.PlayBoard(run);
            run.Execute(new EndDay());
            Assert.Equal((2, Phase.Dawn), (run.Observe().Day, run.Observe().Phase));
            return run;
        }
    }
}
