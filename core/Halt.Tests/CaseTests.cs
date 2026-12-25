#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class CaseTests
    {
        private const int Streams = 1000;

        private static readonly PassengerType[] Types =
        {
            PassengerType.Clean, PassengerType.PaperFault, PassengerType.Smuggler, PassengerType.Liar,
        };

        private static GameRules Rules => RealContent.Rules;

        /// <summary>
        /// The detectors never hear what the generator did, so this is what keeps the two honest. It
        /// also covers that clean people have no tell at all, and that nearly every case is fair at once.
        /// </summary>
        [Fact]
        public void The_detectors_find_exactly_what_was_planted_and_the_cases_are_fair()
        {
            var seen = new ConcurrentDictionary<TellKind, bool>();
            Parallel.For(0, Streams, i =>
            {
                foreach (PassengerType type in Types)
                {
                    IReadOnlyList<Fact> rulebook = RulebookOf(i);
                    CaseDraft draft = Draft(type, i);
                    PersonRecord person = draft.ToRecord(1);
                    var bag = new BagContents(person.Bag, Rules);
                    IReadOnlyList<Tell> tells = Detectors.FindTells(Inspection.Of(person, bag, rulebook, Rules));
                    Assert.Equal(draft.Planted, new SortedSet<TellKind>(tells.Select(t => t.Kind)));
                    Assert.True(Fairness.IsFair(type, tells, DeskTools.All, Rules.Desk.Costs));
                    foreach (TellKind kind in draft.Planted)
                    {
                        seen[kind] = true;
                    }
                }
            });
            Assert.Equal(Enum.GetValues<TellKind>(), seen.Keys.OrderBy(k => k));
        }

        /// <summary>Decision 52. The scale is silent about them, and something free gives them away.</summary>
        [Fact]
        public void One_smuggler_in_three_fools_the_scale()
        {
            var careful = new ConcurrentBag<CaseDraft>();
            Parallel.For(0, Streams, i =>
            {
                CaseDraft draft = Draft(PassengerType.Smuggler, i);
                if (IsCareful(draft))
                {
                    careful.Add(draft);
                }
            });
            Assert.InRange(careful.Count, Streams * 28 / 100, Streams * 40 / 100);
            Assert.All(careful, draft => Assert.Equal(3, draft.Planted.Count));
        }

        /// <summary>The type is only looked at once the honest person is finished, so nothing about them can follow from it.</summary>
        [Fact]
        public void Guilt_never_shows_in_a_name_a_look_an_origin_or_a_kind_of_bag()
        {
            for (int i = 0; i < 100; i++)
            {
                string honest = WhoIs(Draft(PassengerType.Clean, i));
                Assert.All(Types, type => Assert.Equal(honest, WhoIs(Draft(type, i))));
            }

            static string WhoIs(CaseDraft draft) => string.Join(
                "|", draft.BodyId, draft.BagModelId, draft.Passport[FactField.Name], draft.Passport[FactField.Region], draft.ReasonPaper,
                string.Join(",", draft.Face.Details.Select(d => d.Value.ToString())));
        }

        /// <summary>
        /// Builds the same person with and without trouble. Before any tool the two views must have the
        /// same shape and the same ids. Only values may differ, and only the ones a tell or an odd detail is about.
        /// </summary>
        [Fact]
        public void Before_any_tool_the_view_of_a_guilty_passenger_has_the_shape_of_a_clean_one()
        {
            for (int i = 0; i < 100; i++)
            {
                string clean = ShapeOf(ViewOf(Draft(PassengerType.Clean, i)));
                foreach (PassengerType type in Types)
                {
                    CaseDraft draft = Draft(type, i);
                    if (!draft.Planted.Contains(TellKind.MissingDocument))
                    {
                        Assert.Equal(clean, ShapeOf(ViewOf(draft)));
                    }
                }
            }

            static string ShapeOf(PassengerView view) =>
                string.Join("\n", Picture.Of(view).Split('\n').Where(line => !Regex.IsMatch(line, @"\.(Text|Number) = ")));
        }

        [Fact]
        public void Every_plate_and_every_scale_show_the_same_kinds_of_facts_for_everyone()
        {
            for (int i = 0; i < 40; i++)
            {
                IEnumerable<string>[] shapes = Types.Select(type => FactsWithAllTools(Draft(type, i)).Select(f => f.Ref + f.Subject + f.Value.Kind)).ToArray();
                Assert.All(shapes, shape => Assert.Equal(shapes[0], shape));
            }

            static IEnumerable<Fact> FactsWithAllTools(CaseDraft draft)
            {
                var bag = new BagContents(draft.ToRecord(1).Bag, Rules);
                return CaseFacts.OnTheScale(bag).Concat(CaseFacts.ExpectedOnTheScale(bag)).Concat(CaseFacts.Shadows(bag.Interior, bag.Whole, Rules.Materials));
            }
        }

        /// <summary>The number in the fact and the picture on the screen come from the same voxels.</summary>
        [Fact]
        public void A_shadow_is_as_dark_as_its_place_on_the_plate()
        {
            for (int i = 0; i < 30; i++)
            {
                var bag = new BagContents(Draft(PassengerType.Smuggler, i).ToRecord(1).Bag, Rules);
                var plate = new XRayPlate(bag.Whole, Rules.Materials);
                IEnumerable<int> onPlate = bag.Interior.HidingRooms.Select(room => (
                    from y in Enumerable.Range(room.LowY, room.HighY - room.LowY)
                    from x in Enumerable.Range(room.LowX, room.HighX - room.LowX)
                    select plate.Density(x, y, room.LowZ, room.HighZ)).Sum());
                Assert.Equal(onPlate, CaseFacts.Shadows(bag.Interior, bag.Whole, Rules.Materials).Select(f => f.Value.Number));
            }
        }

        [Fact]
        public void An_honest_bag_leans_about_as_its_open_things_say()
        {
            for (int i = 0; i < 100; i++)
            {
                var bag = new BagContents(Draft(PassengerType.Clean, i).ToRecord(1).Bag, Rules);
                Assert.InRange(bag.Lean.X - bag.ExpectedLean.X, -Rules.Desk.Allowances.Lean, Rules.Desk.Allowances.Lean);
                Assert.InRange(bag.Lean.Z - bag.ExpectedLean.Z, -Rules.Desk.Allowances.Lean, Rules.Desk.Allowances.Lean);
                Assert.All(Enumerable.Range(0, bag.Record.Items.Count), item => Assert.True(bag.LiesOpen(item)));
            }
        }

        /// <summary>
        /// Weighing and opening must not tell a careful smuggler from an honest person. This compares
        /// how the two are spread, for each kind of bag and all that anyone can read or add up. The
        /// distance is the biggest difference between the shares of people below any number.
        /// </summary>
        [Fact]
        public void Careful_smugglers_have_bags_like_honest_people()
        {
            string[] names = { "side lean", "depth lean", "weight", "weight that no open thing explains", "number of open things" };
            var readings = new ConcurrentBag<(string Bag, PassengerType Type, bool Careful, long[] Numbers)>();
            Parallel.For(0, 6 * Streams, i =>
            {
                CaseDraft draft = Draft(i % 4 == 0 ? PassengerType.Clean : PassengerType.Smuggler, i);
                readings.Add((draft.BagModelId, draft.Type, IsCareful(draft), ReadingsOf(draft)));
            });

            foreach (var bag in readings.GroupBy(r => r.Bag))
            {
                var honest = bag.Where(r => r.Type == PassengerType.Clean).Select(r => r.Numbers).ToList();
                var careful = bag.Where(r => r.Careful).Select(r => r.Numbers).ToList();
                Assert.InRange(careful.Count, bag.Count(r => r.Type == PassengerType.Smuggler) * 28 / 100, bag.Count(r => r.Type == PassengerType.Smuggler) * 40 / 100);
                for (int n = 0; n < names.Length; n++)
                {
                    long[] a = honest.Select(r => r[n]).ToArray();
                    long[] b = careful.Select(r => r[n]).ToArray();
                    double distance = a.Concat(b).Distinct().Max(number => Math.Abs(ShareUpTo(a, number) - ShareUpTo(b, number)));
                    Assert.True(distance < 0.2, bag.Key + " " + names[n] + ": " + distance + " with " + a.Length + " and " + b.Length);
                }

                // Twins are up to 25 g apart, so nobody can stand out by more than that.
                foreach (int side in new[] { 0, 1 })
                {
                    Assert.All(careful, r => Assert.InRange(r[side], honest.Min(h => h[side]) - 25, honest.Max(h => h[side]) + 25));
                }

                Assert.True(honest.Count(r => Math.Abs(r[0]) > 10) > honest.Count / 3, bag.Key + " hardly ever leans.");
                Assert.True(honest.Max(r => r[3]) - honest.Min(r => r[3]) > 2 * Rules.Desk.Allowances.Weight, bag.Key + " has clothes that anyone can weigh by eye.");
            }

            static long[] ReadingsOf(CaseDraft draft)
            {
                BagInterior interior = Rules.EmptyBag(draft.BagModelId);
                List<PackedItem> open = IsCareful(draft) ? draft.Items.SkipLast(1).ToList() : draft.Items;
                Lean gap = BagContents.LeanGapOf(interior, Clothes.MomentOf(draft.Clothes, Rules), draft.Items, Rules);
                long grams = CaseBuilder.Weigh(draft, Rules);
                return new[] { gap.X, gap.Z, grams, grams - BagContents.MomentOf(interior, default, open, Rules).Grams(interior.Model.VoxelMillimetres), open.Count };
            }

            static double ShareUpTo(long[] some, long number) => some.Count(n => n <= number) / (double)some.Length;
        }

        /// <summary>
        /// The same stream gives the same person with and without trouble. A careful smuggler has to
        /// look the same with the bag open, down to the voxel, and must not move the scale.
        /// </summary>
        [Fact]
        public void Only_the_folds_out_of_sight_get_lighter_for_a_careful_smuggler()
        {
            int careful = 0;
            Parallel.For(0, 200, i =>
            {
                CaseDraft smuggler = Draft(PassengerType.Smuggler, i);
                if (!IsCareful(smuggler))
                {
                    return;
                }

                Interlocked.Increment(ref careful);
                CaseDraft honest = Draft(PassengerType.Clean, i);
                var before = new BagOnDesk(1, honest.ToRecord(1).Bag, Rules);
                var after = new BagOnDesk(1, smuggler.ToRecord(1).Bag, Rules);
                Assert.Equal(before.Seen(true, Array.Empty<BagCut>()), after.Seen(true, Array.Empty<BagCut>()));
                Assert.InRange(after.Contents.Grams - before.Contents.Grams, -2, 2);
                Assert.InRange(after.Contents.Lean.X - before.Contents.Lean.X, -25, 25);
                Assert.InRange(after.Contents.Lean.Z - before.Contents.Lean.Z, -25, 25);
                Assert.True(smuggler.Clothes.Sum(c => c.Unseen) < honest.Clothes.Sum(c => c.Unseen));
            });
            Assert.True(careful > 40);
        }

        /// <summary>The allowance and an honest rounding must never hide something forbidden.</summary>
        [Fact]
        public void Everything_forbidden_outweighs_the_allowance_twice()
        {
            IEnumerable<GoodsDefinition> forbidden = Rules.World.Goods.Where(g => g.Contraband != ContrabandClass.None);
            Assert.All(forbidden, g =>
                Assert.True(Scale.Grams(g.Model.Volume, g.Model.VoxelMillimetres, Rules.Materials) > 2 * Rules.Desk.Allowances.Weight, g.Term.Id));
        }

        [Fact]
        public void Everyone_in_a_run_has_their_own_name()
        {
            var names = new NameList(new Rolls(3), Rules.World.People);
            Assert.Equal(2000, Enumerable.Range(0, 2000).Select(names.Of).Distinct().Count());
            Assert.NotEqual(names.Of(1), new NameList(new Rolls(4), Rules.World.People).Of(1));
        }

        /// <summary>Grace runs over the end of a month and could run over the end of a year.</summary>
        [Fact]
        public void The_rulebook_says_how_to_count_dates()
        {
            IReadOnlyList<Fact> rulebook = RulebookOf(0);
            int month = rulebook.Single(l => l.Ref.Field == FactField.DaysPerMonth).Value.Number;
            int year = month * rulebook.Single(l => l.Ref.Field == FactField.MonthsPerYear).Value.Number;
            for (int date = Calendar.DateOfDay(1); date < Calendar.DateOfDay(1) + year; date++)
            {
                Assert.Equal(Calendar.DayOfMonth(date), Calendar.DayOfMonth(date + month));
                Assert.Equal((Calendar.MonthOf(date) % 12) + 1, Calendar.MonthOf(date + month));
                Assert.Equal(
                    (Calendar.YearOf(date) + 1, Calendar.MonthOf(date), Calendar.DayOfMonth(date)),
                    (Calendar.YearOf(date + year), Calendar.MonthOf(date + year), Calendar.DayOfMonth(date + year)));
            }
        }

        [Fact]
        public void The_order_of_the_stamps_comes_from_the_rulebook()
        {
            IReadOnlyList<Fact> rulebook = RulebookOf(0);
            Tell story = TellsOf(Draft(PassengerType.Liar, 0).ToRecord(1), rulebook)[0];
            Tell paper = TellsOf(Draft(PassengerType.PaperFault, 0).ToRecord(1), rulebook)[0];
            Assert.Equal(Verdict.Detain, Judge.RightVerdict(new[] { story, paper }, rulebook));
            Assert.Equal(Verdict.Refuse, Judge.RightVerdict(new[] { story, paper }, rulebook.Reverse().ToArray()));
        }

        [Fact]
        public void Every_train_has_its_own_mix_of_types()
        {
            var counts = new Dictionary<PassengerType, int>();
            for (int seat = 0; seat < 10000; seat++)
            {
                PassengerType type = Rules.Desk.Shares.Roll(new Rolls(5).For(RollPurpose.PassengerTypes, 1, seat));
                counts[type] = counts.GetValueOrDefault(type) + 1;
            }

            Assert.InRange(counts[PassengerType.Clean], 4300, 4700);
            Assert.InRange(counts[PassengerType.PaperFault], 2300, 2700);
            Assert.InRange(counts[PassengerType.Smuggler], 2300, 2700);
            Assert.InRange(counts[PassengerType.Liar], 400, 600);
        }

        /// <summary>Decision 25: a flap for each right citation, in the suit of what it proves.</summary>
        [Fact]
        public void The_right_stamp_and_the_right_citations_pay_in_the_suits_that_cracked_the_case()
        {
            for (int i = 0; i < 60; i++)
            {
                foreach (PassengerType type in Types.Where(t => t != PassengerType.Clean))
                {
                    PersonRecord person = Draft(type, i).ToRecord(1);
                    IReadOnlyList<Tell> tells = TellsOf(person, RulebookOf(i));
                    Tell first = tells[0];
                    Tell last = tells[tells.Count - 1];
                    CaseResult both = Close(ProofOf(first), ProofOf(last));
                    Assert.True(both.WasRight);
                    Assert.Equal(new[] { first.Suit, last.Suit }, both.Flaps.Select(f => f.Suit));
                    Assert.True(both.Tells[0].WasFound);
                    Assert.Equal(person.Documents.Select(d => d.Kind), both.Documents);

                    CaseResult one = Close(ProofOf(last));
                    Assert.Equal(new[] { last.Suit, last.Suit }, one.Flaps.Select(f => f.Suit));
                    Suit expected = type == PassengerType.PaperFault ? Suit.Paper : type == PassengerType.Smuggler ? Suit.Goods : Suit.Word;
                    Flap guess = Assert.Single(Close().Flaps);
                    Assert.Equal((expected, Rules.Desk.EvidenceValue.Low), (guess.Suit, guess.Value));

                    CaseResult passed = Judge.Close(person, Verdict.Pass, tells, RulebookOf(i), new[] { ProofOf(last) }, Rules.Desk, 1, RandomStream.Create(1, 1));
                    Assert.False(passed.WasRight);
                    Assert.Equal(last.Suit, Assert.Single(passed.Flaps).Suit);

                    CaseResult Close(params Citation[] citations) =>
                        Judge.Close(person, Judge.RightVerdict(tells, RulebookOf(i)), tells, RulebookOf(i), citations, Rules.Desk, 1, RandomStream.Create(1, 1));
                }
            }
        }

        /// <summary>The claim that proves a tell.</summary>
        internal static Citation ProofOf(Tell tell) => new Citation(tell.Fact.Ref, tell.EnoughAlone ? (FactRef?)null : tell.Against[0].Ref);

        /// <summary>A smuggler of the real world, for tests of other parts.</summary>
        internal static PersonRecord Smuggler(int stream, out IReadOnlyList<Tell> tells, out IReadOnlyList<Fact> rulebook)
        {
            rulebook = RulebookOf(stream);
            PersonRecord person = Draft(PassengerType.Smuggler, stream).ToRecord(1);
            tells = TellsOf(person, rulebook);
            return person;
        }

        [Fact]
        public void The_right_stamp_follows_from_the_type_and_the_class_of_goods()
        {
            for (int i = 0; i < 200; i++)
            {
                Assert.Equal(Verdict.Pass, RightFor(PassengerType.Clean));
                Assert.Equal(Verdict.Refuse, RightFor(PassengerType.PaperFault));
                Assert.Equal(Verdict.Detain, RightFor(PassengerType.Liar));
                bool isStrict = Draft(PassengerType.Smuggler, i).Items.Any(p => Rules.World.GoodsById(p.GoodsId).Contraband == ContrabandClass.A);
                Assert.Equal(isStrict ? Verdict.Detain : Verdict.Refuse, RightFor(PassengerType.Smuggler));
                AssertFreeFindingsNeverMislead(i);

                Verdict RightFor(PassengerType type) => Judge.RightVerdict(TellsOf(Draft(type, i).ToRecord(1), RulebookOf(i)), RulebookOf(i));
            }
        }

        /// <summary>
        /// A player who has seen the plate knows where to cut. One cut has to be enough, from the
        /// front, from below or from behind, or a class A thing could not be told from a class B thing.
        /// </summary>
        [Fact]
        public void One_cut_at_the_dark_place_brings_out_whatever_is_hidden()
        {
            Parallel.For(0, 200, i =>
            {
                CaseDraft draft = Draft(PassengerType.Smuggler, i);
                if (draft.Planted.Contains(TellKind.SomethingHidden))
                {
                    BagRecord bag = draft.ToRecord(1).Bag;
                    FaceDirection[] sides = { FaceDirection.Toward, FaceDirection.Down, FaceDirection.Away };
                    Assert.True(sides.Any(side => Finds(bag, bag.Items.Count - 1, side)), "Case " + i);
                }
            });

            static bool Finds(BagRecord record, int item, FaceDirection side)
            {
                var bag = new BagOnDesk(1, record, Rules);
                VoxelVolume whole = bag.Contents.Whole;
                (int u, int v) = MiddleOn(new FaceFrame(whole, side), bag.Contents.BoxOf(item));
                VoxelBox removed = Cutter.Find(whole, Rules.Materials, side, u, v);
                Exposure exposure = bag.ExposureOf(open: false, new[] { new BagCut(side, u, v, removed) });
                return bag.Contents.IsTouchedBy(item, removed, whole) || bag.Contents.CanRecognise(item, exposure);
            }

            // The place on that side right in front of the middle of the box.
            static (int U, int V) MiddleOn(FaceFrame frame, VoxelBox box) => (
                from u in Enumerable.Range(0, frame.SizeU)
                from v in Enumerable.Range(0, frame.SizeV)
                let column = frame.Box(u, v, 0, u + 1, v + 1, frame.Depth)
                where column.Contains(Middle(box))
                select (u, v)).First();

            static VoxelBox Middle(VoxelBox box)
            {
                int x = (box.LowX + box.HighX) / 2;
                int y = (box.LowY + box.HighY) / 2;
                int z = (box.LowZ + box.HighZ) / 2;
                return new VoxelBox(x, y, z, x + 1, y + 1, z + 1);
            }
        }

        /// <summary>
        /// Whoever finds a paper fault or a false story and stamps by it must be right, even with
        /// something hidden in the bag. Only goods that nobody has looked at may leave a question open.
        /// </summary>
        private static void AssertFreeFindingsNeverMislead(int stream)
        {
            IReadOnlyList<Tell> tells = TellsOf(Draft(PassengerType.Smuggler, stream).ToRecord(1), RulebookOf(stream));
            Assert.All(tells.Where(t => t.Suit != Suit.Goods), t => Assert.Equal(Judge.RightVerdict(tells, RulebookOf(stream)), t.Demands));
        }

        private static bool IsCareful(CaseDraft draft) =>
            draft.Planted.Contains(TellKind.SomethingHidden) && !draft.Planted.Contains(TellKind.WeightMismatch) && !draft.Planted.Contains(TellKind.LeanMismatch);

        private static IReadOnlyList<Tell> TellsOf(PersonRecord person, IReadOnlyList<Fact> rulebook) =>
            Detectors.FindTells(Inspection.Of(person, new BagContents(person.Bag, Rules), rulebook, Rules));

        /// <summary>Changes the day with every stream, so that weekdays and bulletins vary.</summary>
        private static IReadOnlyList<Fact> RulebookOf(int stream) => RulebookWriter.Write(1 + (stream % 30), new Rolls((ulong)stream), Rules);

        private static CaseDraft Draft(PassengerType type, int stream) =>
            CaseBuilder.Build(type, new NameList(new Rolls((ulong)stream), Rules.World.People).Of(1), DayTheme.Ordinary, RulebookOf(stream), RandomStream.Create((ulong)stream, 7), Rules);

        private static PassengerView ViewOf(CaseDraft draft)
        {
            PersonRecord person = draft.ToRecord(1);
            return new PassengerView(person, new Knowledge(), 1, new BagOnDesk(1, person.Bag, Rules), mentionsTheme: false, wasCounted: true);
        }
    }
}
