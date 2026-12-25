#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.State;
using Halt.Core.Voxels;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class DeskTests
    {
        [Fact]
        public void The_first_train_has_four_passengers_and_44_pressure()
        {
            Observation now = TestRules.AtTheDesk().Observe();
            Assert.Equal(1, now.Day);
            Assert.Equal(Phase.Train, now.Phase);
            Assert.Equal(4, now.Desk.PassengersOnTrain);
            Assert.Equal(44, now.Desk.Pressure);
        }

        [Fact]
        public void Calling_spends_pressure_and_reports_the_passenger()
        {
            Simulation run = TestRules.AtTheDesk();
            CommandResult result = run.Execute(new CallNextPassenger());

            Assert.True(result.Accepted);
            var called = Assert.IsType<PassengerCalled>(Assert.Single(result.Events));
            Assert.Equal(1, called.Number);
            Assert.Equal(2, called.PressureSpent);
            Assert.Equal(42, called.PressureLeft);
            Assert.Equal(42, run.Observe().Desk.Pressure);
        }

        /// <summary>The truth is only for closed cases: never for whoever is at the desk or still on the train.</summary>
        [Fact]
        public void Only_closed_cases_show_what_was_really_there()
        {
            for (ulong seed = 0; seed < 20; seed++)
            {
                Simulation run = Simulation.StartRun(seed, RealContent.Rules);
                CheckClosed(run, 0);
                run.Execute(new OpenPlatform());
                CheckClosed(run, 0);
                for (int closed = 0; closed < 3; closed++)
                {
                    foreach (Command look in new Command[] { new CallNextPassenger(), new Weigh(), new OpenBag(), new TakeXRay() })
                    {
                        run.Execute(look);
                        CheckClosed(run, closed);
                    }

                    run.Execute(new Stamp(closed == 0 ? Verdict.Pass : closed == 1 ? Verdict.Refuse : Verdict.Detain));
                    CheckClosed(run, closed + 1);
                }

                run.Execute(new SendTrain());
                CheckClosed(run, 4);
                TestRules.PlayBoard(run);
                run.Execute(new EndDay());
                CheckClosed(run, 0);
            }

            static void CheckClosed(Simulation run, int expected)
            {
                DeskView desk = run.Observe().Desk;
                Assert.Equal(expected, desk.ClosedCases.Count);
                Assert.Equal(desk.Results, desk.ClosedCases.Select(c => c.Result));
                Assert.DoesNotContain(desk.ClosedCases, c => c.Result.PersonId == desk.Passenger?.PersonId);
            }
        }

        [Fact]
        public void A_closed_case_shows_where_each_tell_was()
        {
            var pointedAt = new HashSet<TellKind>();
            for (ulong seed = 0; seed < 150; seed++)
            {
                Simulation run = TestRules.AtTheDesk(seed, RealContent.Rules);
                run.Execute(new SendTrain());
                foreach (ClosedCaseView closed in run.Observe().Desk.ClosedCases)
                {
                    Assert.Equal(closed.Result.Documents, closed.Documents.Select(d => d.Kind));
                    Assert.Equal(closed.Result.Tells, closed.Places.Select(p => p.Tell));
                    foreach (TellPlace place in closed.Places)
                    {
                        Check(place, closed);
                        pointedAt.Add(place.Tell.Kind);
                    }
                }
            }

            Assert.Equal(Enum.GetValues<TellKind>(), pointedAt.OrderBy(k => k));

            static void Check(TellPlace place, ClosedCaseView closed)
            {
                Fact wrong = place.Tell.Fact;
                Assert.Equal(wrong.Ref.Source == FactSource.Document, place.Document != null);
                Assert.Equal(place.Tell.Kind == TellKind.ForbiddenGoods, place.Item != null);
                if (place.Document != null)
                {
                    Assert.Equal(wrong.Value, closed.Documents[place.Document.Value].Facts.Single(f => f.Ref.Field == place.Field).Value);
                }

                if (place.Tell.Kind == TellKind.SomethingHidden)
                {
                    Assert.Contains(closed.Bag.Items, i => i.HidingPlace == place.HidingPlace!.Name);
                    Assert.True(closed.Bag.Whole.CountSolid(place.HidingPlace!.Box) > 0);
                }

                if (place.Item != null)
                {
                    Assert.Equal(wrong.Value, place.Item.Fact.Value);
                    Assert.True(closed.Bag.Whole.CountSolid(place.Item.Box) > 0);
                    Assert.Equal(place.Item.HidingPlace, place.HidingPlace?.Name ?? "");
                    Assert.True(place.HidingPlace == null || place.HidingPlace.Box.Contains(place.Item.Box));
                }
            }
        }

        [Fact]
        public void An_empty_train_refuses_and_changes_nothing()
        {
            Simulation run = TestRules.AtTheDesk();
            for (int i = 0; i < 4; i++)
            {
                TestRules.Process(run);
            }

            AssertRefused(run, new CallNextPassenger(), Rejection.NoPassengersLeft);
        }

        [Fact]
        public void Too_little_pressure_refuses_and_changes_nothing()
        {
            // 4 passengers x 1 Pressure pays for one call at 3.
            Simulation run = TestRules.AtTheDesk(9, TestRules.With(1, 3, 1));
            TestRules.Process(run);
            AssertRefused(run, new CallNextPassenger(), Rejection.NotEnoughPressure);
        }

        [Fact]
        public void Nobody_can_be_called_before_the_platform_opens() =>
            AssertRefused(Simulation.StartRun(9, TestRules.Default()), new CallNextPassenger(), Rejection.NotInThisPhase);

        [Fact]
        public void Sending_the_train_counts_who_was_not_checked()
        {
            Simulation run = TestRules.AtTheDesk();
            run.Execute(new CallNextPassenger());
            CommandResult result = run.Execute(new SendTrain());

            // The one at the desk was never stamped either.
            Assert.Equal(4, result.Events.OfType<TrainLeft>().Single().Unprocessed.Count);
            Assert.All(run.Observe().Desk.Results, r => Assert.Null(r.Verdict));
            Assert.All(run.Observe().Desk.Results, r => Assert.True(r.WasRight));
            Assert.NotEqual(Phase.Train, run.Observe().Phase);
        }

        [Fact]
        public void The_next_passenger_waits_for_the_stamp()
        {
            Simulation run = AtTheCounter();
            AssertRefused(run, new CallNextPassenger(), Rejection.SomeoneIsWaiting);
            run.Execute(new Stamp(Verdict.Pass));
            Assert.Null(run.Observe().Desk.Passenger);
            AssertRefused(run, new Weigh(), Rejection.NobodyAtTheDesk);
            Assert.True(run.Execute(new CallNextPassenger()).Accepted);
        }

        [Fact]
        public void Every_tool_costs_what_the_view_says_and_works_once()
        {
            var tools = new (Command Command, Func<DeskCosts, int> Cost)[]
            {
                (new Weigh(), c => c.Weigh), (new OpenBag(), c => c.OpenBag), (new TakeXRay(), c => c.XRay),
            };
            Simulation run = AtTheCounter();
            foreach ((Command command, Func<DeskCosts, int> cost) in tools)
            {
                DeskView before = run.Observe().Desk;
                Assert.True(run.Execute(command).Accepted);
                Assert.Equal(before.Pressure - cost(before.Costs), run.Observe().Desk.Pressure);
                Assert.True(cost(before.Costs) > 0);
                AssertRefused(run, command, Rejection.NothingNew);
            }
        }

        [Fact]
        public void A_plate_can_be_taken_again_after_a_cut()
        {
            Simulation run = AtTheCounter();
            run.Execute(new TakeXRay());
            Assert.Equal(0, run.Observe().Desk.Passenger!.Plate!.AfterCuts);
            run.Execute(new Cut(FaceDirection.Toward, 12, 10));
            Assert.Equal(0, run.Observe().Desk.Passenger!.Plate!.AfterCuts);
            Assert.True(run.Execute(new TakeXRay()).Accepted);
            Assert.Equal(1, run.Observe().Desk.Passenger!.Plate!.AfterCuts);
        }

        [Fact]
        public void A_cut_hands_over_the_real_voxels_it_took_out()
        {
            Simulation run = AtTheCounter();
            VoxelVolume before = run.Observe().Desk.Passenger!.Bag.Closed;
            var cut = Assert.IsType<BagWasCut>(Assert.Single(run.Execute(new Cut(FaceDirection.Toward, 12, 10)).Events));
            VoxelBox box = cut.Cut.Removed;
            Assert.Equal((box.HighX - box.LowX, box.HighY - box.LowY, box.HighZ - box.LowZ), (cut.Pieces.SizeX, cut.Pieces.SizeY, cut.Pieces.SizeZ));
            Assert.Equal(before[box.LowX, box.LowY, box.LowZ], cut.Pieces[0, 0, 0]);
            Assert.True(cut.Pieces.CountSolid() > 0);
            Assert.Equal(cut.Pieces, Assert.Single(run.Observe().Desk.Passenger!.Bag.Pieces));
        }

        [Fact]
        public void A_cut_says_what_to_draw_again()
        {
            Simulation run = AtTheCounter();
            var closed = (BagWasCut)run.Execute(new Cut(FaceDirection.Toward, 12, 10)).Events[0];
            Assert.False(closed.ChangedInClosed.IsEmpty);
            Assert.Null(closed.ChangedInOpened);

            run.Execute(new OpenBag());
            var open = (BagWasCut)run.Execute(new Cut(FaceDirection.Away, 12, 10)).Events[0];
            BagView bag = run.Observe().Desk.Passenger!.Bag;
            Assert.Equal((bag.ChangedInClosed, bag.ChangedInOpened), (open.ChangedInClosed, open.ChangedInOpened));
            Assert.False(open.ChangedInOpened!.Value.IsEmpty);
        }

        /// <summary>
        /// Taps every side of every voxel that shows, on the closed bag, on the open one and on the
        /// front lying on the desk. The cut must be legal and go through the place that was tapped.
        /// </summary>
        [Fact]
        public void Every_tap_on_the_bag_means_a_cut_through_that_place()
        {
            Simulation run = AtTheCounter();
            run.Execute(new OpenBag());
            BagView bag = run.Observe().Desk.Passenger!.Bag;
            VoxelBox lid = bag.Front[0];
            int behind = 0;
            foreach (VoxelVolume volume in new[] { bag.Closed, bag.Opened! })
            {
                for (int z = 0; z < volume.SizeZ; z += 3)
                {
                    for (int y = 0; y < volume.SizeY; y += 3)
                    {
                        for (int x = 0; x < volume.SizeX; x += 3)
                        {
                            for (var side = FaceDirection.Right; volume[x, y, z] != VoxelVolume.Air && side <= FaceDirection.Toward; side++)
                            {
                                Cut cut = bag.CutAt(x, y, z, side);
                                var frame = new FaceFrame(bag.Closed, cut.Face);
                                VoxelBox column = frame.Box(cut.U, cut.V, 0, cut.U + 1, cut.V + 1, frame.Depth);
                                Assert.True(column.Contains(new VoxelBox(x, y, z, x + 1, y + 1, z + 1)));
                                Assert.True(cut.Face == side || (int)cut.Face / 2 == (int)side / 2);
                                behind += cut.Face == side ? 0 : 1;
                            }
                        }
                    }
                }
            }

            Assert.True(behind > 0);

            // The middle of the front from its outer side and from its inner side, which lies face up on the desk.
            (int middleX, int middleY) = ((lid.LowX + lid.HighX) / 2, (lid.LowY + lid.HighY) / 2);
            int outer = Enumerable.Range(0, lid.HighZ).First(z => bag.Closed[middleX, middleY, z] != VoxelVolume.Air);
            foreach ((int z, FaceDirection side) in new[] { (outer, FaceDirection.Toward), (lid.HighZ - 1, FaceDirection.Away) })
            {
                Cut cut = bag.CutAt(middleX, middleY, z, side);
                Assert.Equal((FaceDirection.Toward, middleX, middleY), (cut.Face, cut.U, cut.V));
            }

            // The inside of the back wall means the back of the bag.
            Assert.Equal(FaceDirection.Away, bag.CutAt(middleX, middleY, bag.Closed.SizeZ - 1, FaceDirection.Toward).Face);
            Assert.True(run.Execute(bag.CutAt(middleX, middleY, bag.Closed.SizeZ - 1, FaceDirection.Toward)).Accepted);
            Assert.Throws<ArgumentException>(() => bag.CutAt(-1, 0, 0, FaceDirection.Toward));
        }

        [Fact]
        public void The_lean_to_expect_comes_up_once_the_bag_was_weighed_and_opened()
        {
            GameRules rules = TestRules.Default();
            int allowance = rules.Desk.Allowances.Lean;
            foreach (bool weighFirst in new[] { true, false })
            {
                Simulation run = AtTheCounter();
                run.Execute(weighFirst ? new Weigh() : (Command)new OpenBag());
                PassengerView halfway = run.Observe().Desk.Passenger!;
                Assert.Equal(weighFirst, halfway.Lean != null);
                Assert.Null(halfway.ExpectedLean);

                run.Execute(weighFirst ? new OpenBag() : (Command)new Weigh());
                PassengerView done = run.Observe().Desk.Passenger!;
                Assert.InRange(done.Lean!.Side.Value.Number - done.ExpectedLean!.Side.Value.Number, -allowance, allowance);
                Assert.InRange(done.Lean.Depth.Value.Number - done.ExpectedLean.Depth.Value.Number, -allowance, allowance);

                // Anyone can follow the sum from the view and the catalogue.
                MassMoment sum = done.Bag.Items.Aggregate(done.Bag.EmptyBag, (all, item) => all.Plus(
                    MassMoment.InTheMiddleOf(item.Box, Balance.Of(rules.World.GoodsById(item.Fact.Value.Text).Model.Volume, rules.Materials).Mass)));
                Lean guess = Balance.Lean(sum, done.Bag.Closed.SizeX, done.Bag.Closed.SizeZ, rules.Models.Single(m => m.Id == done.Bag.ModelId).VoxelMillimetres);
                Assert.Equal((guess.X, guess.Z), (done.ExpectedLean.Side.Value.Number, done.ExpectedLean.Depth.Value.Number));
            }
        }

        [Fact]
        public void A_run_keeps_its_voice_and_other_runs_have_others()
        {
            GameRules rules = TestRules.Default();
            Simulation run = AtTheCounter();
            int voice = run.Observe().Voice;
            run.Execute(new Weigh());
            Assert.Equal(voice, run.Observe().Voice);
            int[] voices = Enumerable.Range(0, 200).Select(seed => Simulation.StartRun((ulong)seed, rules).Observe().Voice).ToArray();
            Assert.All(voices, v => Assert.InRange(v, 0, 1023));
            Assert.Equal(voices, Enumerable.Range(0, 200).Select(seed => Simulation.StartRun((ulong)seed, rules).Observe().Voice));
            Assert.True(voices.Distinct().Count() > 150);
        }

        [Fact]
        public void Cuts_beside_the_bag_are_refused()
        {
            Simulation run = AtTheCounter();
            AssertRefused(run, new Cut(FaceDirection.Toward, -1, 4), Rejection.NothingToCut);
            AssertRefused(run, new Cut(FaceDirection.Toward, 24, 4), Rejection.NothingToCut);
            AssertRefused(run, new Cut((FaceDirection)6, 4, 4), Rejection.NothingToCut);
        }

        [Fact]
        public void Asking_needs_two_known_facts_of_one_kind()
        {
            Simulation run = AtTheCounter();
            AssertRefused(run, new Ask(ScaleWeight, WaybillWeight), Rejection.UnknownFact);
            AssertRefused(run, new Ask(FaceHeight, WaybillWeight), Rejection.NotComparable);
            AssertRefused(run, new Ask(FaceHeight, FaceHeight), Rejection.NotComparable);

            Assert.Equal(ExpectedReply(FaceHeight, PassportHeight), ReplyTo(run, new Ask(FaceHeight, PassportHeight)));
            AssertRefused(run, new Ask(PassportHeight, FaceHeight), Rejection.NothingNew);

            run.Execute(new Weigh());
            Assert.Equal(ExpectedReply(ScaleWeight, WaybillWeight), ReplyTo(run, new Ask(ScaleWeight, WaybillWeight)));
            Assert.Equal(2, run.Observe().Desk.Passenger!.Questions.Count);

            // Honest people always have a good reason when two facts differ.
            Reply ExpectedReply(FactRef first, FactRef second)
            {
                PassengerView person = run.Observe().Desk.Passenger!;
                return person.Find(first)!.Value.Equals(person.Find(second)!.Value) ? Reply.NothingToExplain : Reply.GoodReason;
            }
        }

        [Fact]
        public void At_most_two_citations_and_each_can_be_taken_back()
        {
            Simulation run = AtTheCounter();
            AssertRefused(run, new Cite(ScaleWeight), Rejection.UnknownFact);
            AssertRefused(run, new Cite(FaceHeight, FaceHeight), Rejection.NotComparable);
            Assert.True(run.Execute(new Cite(FaceHeight, PassportHeight)).Accepted);
            AssertRefused(run, new Cite(PassportHeight, FaceHeight), Rejection.NothingNew);
            Assert.True(run.Execute(new Cite(FaceHeight)).Accepted);
            AssertRefused(run, new Cite(WaybillWeight), Rejection.TooManyCitations);
            AssertRefused(run, new Withdraw(2), Rejection.NoSuchCitation);
            Assert.True(run.Execute(new Withdraw(0)).Accepted);
            Assert.Equal(FaceHeight, Assert.Single(run.Observe().Desk.Passenger!.Citations).First);
        }

        [Theory]
        [InlineData(Verdict.Pass, true, Suit.Coin, 1)]
        [InlineData(Verdict.Settle, true, Suit.Coin, 1)]
        [InlineData(Verdict.Refuse, false, Suit.Soot, 1)]
        [InlineData(Verdict.Detain, false, Suit.Soot, 1)]
        [InlineData(Verdict.Seal, false, Suit.Soot, 2)]
        public void A_stamp_on_a_clean_passenger_pays_or_costs(Verdict verdict, bool isRight, Suit suit, int count)
        {
            Simulation run = TestRules.AtTheDesk();
            FlapsView before = run.Observe().Flaps;
            CaseResult result = TestRules.Process(run, verdict);
            Assert.Equal(isRight, result.WasRight);
            Assert.Equal(PassengerType.Clean, result.Type);
            Assert.Empty(result.Tells);
            Assert.Equal(Enumerable.Repeat(suit, count), result.Flaps.Select(f => f.Suit));

            FlapsView after = run.Observe().Flaps;
            Assert.Equal(before.Evidence.Count + (isRight ? count : 0), after.Evidence.Count);
            Assert.Equal(before.Pool.Count + (isRight ? 0 : count), after.Pool.Count);
        }

        /// <summary>SETTLE waits for the town and SEAL for Hollows. What is on the desk but does nothing only confuses.</summary>
        [Fact]
        public void A_stamp_that_nothing_needs_yet_is_refused_with_its_reason()
        {
            GameRules rules = RealContent.Rules;
            Verdict[] unused = { Verdict.Settle, Verdict.Seal };
            Simulation run = TestRules.AtTheDesk(4, rules);
            AssertRefused(run, new Stamp(Verdict.Seal), Rejection.NobodyAtTheDesk);
            run.Execute(new CallNextPassenger());

            Assert.Equal(Enum.GetValues<Verdict>().Select(v => (v, !unused.Contains(v))), run.Observe().Desk.Stamps.Select(s => (s.Verdict, s.IsInUse)));
            Assert.All(unused, stamp => AssertRefused(run, new Stamp(stamp), Rejection.StampNotInUse));
            Assert.Equal(new[] { Verdict.Pass, Verdict.Refuse, Verdict.Detain }, run.LegalCommands().OfType<Stamp>().Select(s => s.Verdict));
            var text = new GameText(PlayedText.Content);
            Assert.Equal(2, unused.Select(text.WhyNotInUse).Distinct().Count());
            Assert.All(text.Rulebook(run.Observe().Desk.Rulebook), section => Assert.DoesNotContain("SETTLE", section.Note ?? ""));
        }

        [Fact]
        public void The_rulebook_is_there_from_the_first_dawn()
        {
            Observation dawn = Simulation.StartRun(9, TestRules.Default()).Observe();
            Assert.Equal(Phase.Dawn, dawn.Phase);
            Assert.NotEmpty(dawn.Desk.Rulebook);
            Assert.All(dawn.Desk.Rulebook, (line, i) => Assert.Equal((FactSource.Rulebook, i), (line.Ref.Source, line.Ref.Index)));
        }

        /// <summary>Also covers that a look at the run changes nothing.</summary>
        [Fact]
        public void A_save_after_any_command_shows_the_same_state_and_the_same_view()
        {
            for (ulong seed = 0; seed < 12; seed++)
            {
                Simulation run = TestRules.AtTheDesk(seed, TestRules.Mixed());
                RandomStream choice = RandomStream.Create(seed, 5);
                while (run.Observe().Phase == Phase.Train)
                {
                    IReadOnlyList<Command> legal = run.LegalCommands();
                    run.Execute(legal[choice.Range(0, legal.Count)]);
                    Simulation loaded = Simulation.FromSnapshot(run.TakeSnapshot(), TestRules.Mixed());
                    Assert.Equal(run.StateHash(), loaded.StateHash());
                    Assert.Equal(Picture.Of(run.Observe()), Picture.Of(loaded.Observe()));
                    Assert.Equal(run.LegalCommands().Count, loaded.LegalCommands().Count);
                }
            }
        }

        [Fact]
        public void People_another_area_wants_come_first_and_ids_are_never_used_twice()
        {
            RunState state = RunState.New(3);
            state.Desk.Expected.Add(PassengerType.Liar);
            Fill();
            Assert.Empty(state.Desk.Expected);
            Assert.Equal(PassengerType.Liar, state.Desk.Train[0].Type);
            int[] first = state.Desk.Train.Select(p => p.Id).ToArray();
            state.Desk.Clear();
            Fill();
            Assert.Empty(first.Intersect(state.Desk.Train.Select(p => p.Id)));

            void Fill()
            {
                GameRules rules = TestRules.Default();
                state.Desk.Context = new DeskContext(DeskTools.All, RulebookWriter.Write(1, state.Rolls, rules));
                Arrival.Fill(state, rules, rules.Desk.Costs);
            }
        }

        [Fact]
        public void A_save_with_goods_that_are_gone_is_refused()
        {
            GameRules rules = TestRules.Default();
            byte[] snapshot = TestRules.AtTheDesk(4).TakeSnapshot();
            WorldDefinition world = rules.World;
            var poorer = new WorldDefinition(world.Regions, world.Places, world.Purposes, world.People, Array.Empty<GoodsDefinition>(), world.Themes);
            var changed = new GameRules(rules.Desk, poorer, rules.Board, rules.Materials, rules.Models, rules.Seals, 2);
            Assert.Throws<DataFormatException>(() => Simulation.FromSnapshot(snapshot, changed));
        }

        private static readonly FactRef FaceHeight = new FactRef(FactSource.Face, 0, FactField.Height);
        private static readonly FactRef PassportHeight = new FactRef(FactSource.Document, 0, FactField.Height);
        private static readonly FactRef WaybillWeight = new FactRef(FactSource.Document, 3, FactField.Weight);
        private static readonly FactRef ScaleWeight = new FactRef(FactSource.Scale, 0, FactField.Weight);

        private static Simulation AtTheCounter()
        {
            Simulation run = TestRules.AtTheDesk();
            run.Execute(new CallNextPassenger());
            return run;
        }

        private static Reply ReplyTo(Simulation run, Ask ask) =>
            (Reply)run.Execute(ask).Events.OfType<QuestionAnswered>().Single().Answer.Value.Number;

        private static void AssertRefused(Simulation run, Command command, Rejection reason)
        {
            ulong before = run.StateHash();
            CommandResult result = run.Execute(command);
            Assert.Equal(reason, result.Rejection);
            Assert.Empty(result.Events);
            Assert.Equal(before, run.StateHash());
        }
    }
}
