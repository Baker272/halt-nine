#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.State;
using Xunit;

namespace Halt.Tests
{
    /// <summary>A claim is judged by the fault it names, not by which of the lines about it the player picked.</summary>
    public class ClaimTests
    {
        private const int Runs = 400;

        private static readonly GameText Text = new GameText(PlayedText.Content);

        private static GameRules Rules => PlayedText.Content.Rules;

        private static readonly Lazy<List<Case>> Cases = new Lazy<List<Case>>(() => Enumerable.Range(0, Runs).SelectMany(CasesOf).ToList());

        [Fact]
        public void Every_fact_that_shows_a_fault_proves_it()
        {
            var kinds = new HashSet<TellKind>();
            foreach (Case known in Cases.Value)
            {
                foreach (Tell tell in known.Tells)
                {
                    kinds.Add(tell.Kind);
                    Assert.Equal(tell.EnoughAlone, tell.IsProvenBy(tell.Fact.Ref, null));
                    foreach (Fact other in tell.Against)
                    {
                        Assert.True(tell.IsProvenBy(tell.Fact.Ref, other.Ref), tell.Kind + " with " + other.Ref);
                        Assert.True(tell.IsProvenBy(other.Ref, tell.Fact.Ref), tell.Kind + " with " + other.Ref);
                    }

                    Assert.True(tell.IsProvenBy(tell.Fact.Ref, tell.Rule.Ref) || tell.Kind == TellKind.PapersDisagree || tell.Kind == TellKind.NameSpelledTwoWays);
                }
            }

            Assert.Equal(Enum.GetValues<TellKind>(), kinds.OrderBy(k => k));
        }

        /// <summary>The second stranger knew that East Tilling is no stop and lost the claim over the line they picked.</summary>
        [Fact]
        public void Any_line_about_the_fault_will_do()
        {
            int towns = 0;
            int sights = 0;
            foreach (Case known in Cases.Value)
            {
                foreach (Tell tell in known.Tells.Where(t => t.Kind == TellKind.NotOnThisLine))
                {
                    towns++;
                    Assert.All(known.Lines(FactField.Stop), stop => Assert.True(tell.IsProvenBy(tell.Fact.Ref, stop.Ref)));
                    Assert.All(known.Lines(FactField.SerialMultiple), other => Assert.False(tell.IsProvenBy(tell.Fact.Ref, other.Ref)));
                }

                foreach (Tell tell in known.Tells.Where(t => t.Kind == TellKind.WrongLandmark))
                {
                    sights++;
                    foreach (Fact going in known.Facts.Where(f => f.Ref.Field == FactField.Destination))
                    {
                        Assert.True(tell.IsProvenBy(tell.Fact.Ref, going.Ref));
                        Assert.All(known.Lines(FactField.Landmark), line => Assert.True(tell.IsProvenBy(going.Ref, line.Ref)));
                    }
                }
            }

            Assert.True(towns > 0 && sights > 0);
        }

        /// <summary>No choice of line makes a claim true that names a fault nobody has.</summary>
        [Fact]
        public void A_right_claim_always_holds_what_is_wrong()
        {
            var meanings = new HashSet<ClaimMeaning>();
            foreach (Case known in Cases.Value.Take(300))
            {
                foreach (Citation claim in known.AllClaims())
                {
                    meanings.Add(claim.Meaning);
                    List<Tell> proven = known.Tells.Where(t => t.IsProvenBy(claim.First, claim.Second)).ToList();
                    Assert.False(claim.Meaning == ClaimMeaning.Nothing && proven.Count > 0);
                    foreach (Tell tell in proven.Where(t => t.Kind != TellKind.WrongLandmark))
                    {
                        bool isMeasure = tell.Kind == TellKind.PhotoMismatch || tell.Kind == TellKind.LeanMismatch;
                        IEnumerable<FactRef> wrong = tell.Against.Where(f => isMeasure && f.Ref.Source != FactSource.Rulebook).Append(tell.Fact).Select(f => f.Ref);
                        Assert.Contains(wrong, w => w.Equals(claim.First) || (claim.Second != null && w.Equals(claim.Second.Value)));
                    }
                }
            }

            Assert.Equal(Enum.GetValues<ClaimMeaning>(), meanings.OrderBy(m => m));
        }

        /// <summary>What lies on the desk at the call costs nothing, so it must never prove anything about the bag.</summary>
        [Fact]
        public void Nothing_about_a_bag_can_be_proven_before_a_tool_was_used()
        {
            int weights = 0;
            foreach (Case known in Cases.Value.Where(c => c.Tells.Any(t => t.Suit == Suit.Goods)))
            {
                List<Citation> free = Case.Pairs(known.FreeFacts.Concat(known.Rulebook).ToList()).ToList();
                foreach (Tell tell in known.Tells.Where(t => t.Suit == Suit.Goods))
                {
                    weights += tell.Kind == TellKind.WeightMismatch ? 1 : 0;
                    Assert.DoesNotContain(free, claim => tell.IsProvenBy(claim.First, claim.Second));
                }
            }

            Assert.True(weights > 0);

            // A wrong sight can be claimed with the town alone, which is fair while everybody names their sight at once.
            Assert.All(
                Cases.Value.SelectMany(c => c.Tells.Select(tell => (Case: c, Tell: tell))).Where(c => c.Tell.Kind == TellKind.WrongLandmark),
                c => Assert.Contains(c.Case.FreeFacts, fact => fact.Ref.Equals(c.Tell.Fact.Ref)));
        }

        [Fact]
        public void No_claim_proves_two_faults()
        {
            foreach (Case known in Cases.Value.Where(c => c.Tells.Count > 1))
            {
                Assert.All(known.AllClaims(), claim => Assert.InRange(known.Tells.Count(t => t.IsProvenBy(claim.First, claim.Second)), 0, 1));
            }
        }

        /// <summary>
        /// Three papers with three spellings would be two faults that one claim shows. Nothing makes such
        /// a case today. If something does one day, the claim still counts once.
        /// </summary>
        [Fact]
        public void One_claim_never_counts_twice()
        {
            Case any = Cases.Value.First(c => c.Tells.Any(t => t.Kind == TellKind.NameSpelledTwoWays));
            Tell real = any.Tells.First(t => t.Kind == TellKind.NameSpelledTwoWays);
            Fact one = real.Fact;
            Fact other = real.Against[0];
            Tell[] both = { new Tell(real.Kind, real.Suit, real.Rule, one, new[] { other }, false), new Tell(real.Kind, real.Suit, real.Rule, other, new[] { one }, false) };
            var claim = new Citation(one.Ref, other.Ref);
            var nothing = new Citation(any.Rulebook[0].Ref, any.Rulebook[1].Ref);
            Verdict right = Judge.RightVerdict(both, any.Rulebook);

            Assert.All(both, tell => Assert.True(tell.IsProvenBy(claim.First, claim.Second)));
            Assert.Equal(2, any.Close(both, right, claim).Flaps.Count);
            CaseResult cancelled = any.Close(both, right, claim, nothing);
            Assert.True(cancelled.WasProofCancelled);
            Assert.Single(cancelled.Flaps);
        }

        [Fact]
        public void The_sentence_says_what_is_claimed_and_never_whether_it_is_true()
        {
            var said = new Dictionary<ClaimMeaning, string>();
            foreach (ulong seed in Enumerable.Range(0, 40).Select(i => (ulong)i))
            {
                Simulation run = TestRules.AtTheDesk(seed, Rules);
                while (run.Execute(new CallNextPassenger()).Accepted)
                {
                    foreach (Command look in new Command[] { new Weigh(), new OpenBag(), new TakeXRay() })
                    {
                        run.Execute(look);
                    }

                    Observation now = run.Observe();
                    List<Fact> facts = now.Desk.Passenger!.Facts.Concat(now.Desk.Rulebook).ToList();
                    foreach (Citation claim in Case.Pairs(facts))
                    {
                        string sentence = Text.Claim(now, claim.First, claim.Second).ToString();
                        Assert.InRange(sentence.Length, 1, 120);
                        Assert.DoesNotContain("{", sentence);
                        if (claim.Second != null)
                        {
                            Assert.Equal(sentence.Length, Text.Claim(now, claim.Second.Value, claim.First).ToString().Length);
                        }

                        said[claim.Meaning] = sentence;
                    }

                    run.Execute(new Stamp(Verdict.Pass));
                }
            }

            Assert.Equal(Enum.GetValues<ClaimMeaning>(), said.Keys.OrderBy(m => m));
            Assert.Equal(said.Count, said.Values.Distinct().Count());

        }

        private static IEnumerable<Case> CasesOf(int seed)
        {
            RunState state = RunState.New((ulong)seed);
            int day = (seed % 9) + 1;
            state.Desk.Context = new DeskContext(DeskTools.All, RulebookWriter.Write(day, state.Rolls, Rules));
            Arrival.Fill(state, Rules, Rules.Desk.Costs);
            return state.Desk.Train.Select(person => new Case(person, state.Desk.TellsOf(person, Rules), state.Desk.Context.Rulebook));
        }

        private sealed class Case
        {
            private readonly PersonRecord _person;

            public Case(PersonRecord person, IReadOnlyList<Tell> tells, IReadOnlyList<Fact> rulebook)
            {
                _person = person;
                Tells = tells;
                Rulebook = rulebook;
                Facts = Inspection.Of(person, new BagContents(person.Bag, Rules), rulebook, Rules).Facts;
            }

            public IReadOnlyList<Tell> Tells { get; }

            public IReadOnlyList<Fact> Rulebook { get; }

            public IReadOnlyList<Fact> Facts { get; }

            /// <summary>What the player sees as soon as somebody steps up.</summary>
            public IReadOnlyList<Fact> FreeFacts => CaseFacts.Free(_person);

            public IEnumerable<Fact> Lines(FactField field) => Rulebook.Where(line => line.Ref.Field == field);

            public IEnumerable<Citation> AllClaims() => Pairs(Facts.Concat(Rulebook).ToList());

            public CaseResult Close(IReadOnlyList<Tell> tells, Verdict stamp, params Citation[] claims) =>
                Judge.Close(_person, stamp, tells, Rulebook, claims, Rules.Desk, 1, RandomStream.Create(1, 1));

            public static IEnumerable<Citation> Pairs(List<Fact> facts)
            {
                for (int i = 0; i < facts.Count; i++)
                {
                    yield return new Citation(facts[i].Ref, null);
                    for (int j = i + 1; j < facts.Count; j++)
                    {
                        yield return new Citation(facts[i].Ref, facts[j].Ref);
                    }
                }
            }
        }
    }
}
