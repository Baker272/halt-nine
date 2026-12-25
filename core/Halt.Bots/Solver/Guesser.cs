#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Randomness;
using Halt.Core.Rules;

namespace Halt.Bots.Solver
{
    /// <summary>What a <see cref="Guesser"/> goes by, beside the number of people who are left.</summary>
    [Flags]
    public enum Hints
    {
        None = 0,

        /// <summary>The conductor's tally.</summary>
        Tally = 1,

        /// <summary>Compares papers and story, which costs no Pressure.</summary>
        Papers = 2,
    }

    /// <summary>What a <see cref="Guesser"/> claims.</summary>
    public enum ClaimHabit
    {
        /// <summary>Only what it saw. Without <see cref="Hints.Papers"/> that is nothing.</summary>
        Honest,

        /// <summary>Two claims at random, but none about anything where the tally is at zero.</summary>
        Random,

        /// <summary>The same with the two claims that are most often true.</summary>
        BestOdds,

        /// <summary>Only the one claim that is most often true.</summary>
        BestSingle,
    }

    /// <summary>
    /// Never spends Pressure on a tool, and stamps what is most often right in its situation. It
    /// learned that from other trains, so hardly anyone who knows only this much can stamp better.
    /// It shows what can be had without working at the desk.
    /// </summary>
    public sealed class Guesser : IDeskPlayer
    {
        private const int MostClaims = 2;

        /// <summary>Far from the seeds that reports play, so that it never knows a train beforehand.</summary>
        private const ulong FirstLesson = 1_000_000;

        private static readonly Verdict[] Stamps = { Verdict.Pass, Verdict.Refuse, Verdict.Detain };

        private readonly Catalogue _catalogue;
        private readonly Hints _hints;
        private readonly ClaimHabit _claims;
        private readonly Dictionary<Situation, Verdict> _bestStamp = new Dictionary<Situation, Verdict>();
        /// <summary>How often each kind of claim is right about someone who has that kind of trouble.</summary>
        private readonly Dictionary<(FactSource, FactField, FactSource?, FactField?), double> _odds = new Dictionary<(FactSource, FactField, FactSource?, FactField?), double>();

        /// <summary>Learns from the first days of that many runs with the same options.</summary>
        public Guesser(GameRules rules, int lessons, int days, RunOptions options, Hints hints, ClaimHabit claims = ClaimHabit.Honest)
        {
            if (claims != ClaimHabit.Honest && !hints.HasFlag(Hints.Tally))
            {
                throw new ArgumentException("Guessed claims go by the tally.", nameof(claims));
            }

            _catalogue = new Catalogue(rules);
            _hints = hints;
            _claims = claims;
            List<Lesson> seen = Enumerable.Range(0, lessons).AsParallel().AsOrdered().SelectMany(i =>
            {
                var learned = new List<Lesson>();
                FairnessAudit.PlayDays(Simulation.StartRun(FirstLesson + (ulong)i, rules, options), days, run => Watch(run, learned));
                return learned;
            }).ToList();
            foreach (IGrouping<Situation, Lesson> alike in seen.GroupBy(l => l.Situation))
            {
                _bestStamp[alike.Key] = Stamps.OrderByDescending(stamp => alike.Count(l => l.Right == stamp)).First();
            }

            foreach (var alike in seen.SelectMany(l => l.Claims).GroupBy(c => c.Shape))
            {
                _odds[alike.Key] = alike.Average(c => c.IsTrue ? 1.0 : 0.0);
            }
        }

        public IReadOnlyList<SolvedCase> PlayTrain(Simulation run)
        {
            var cases = new List<SolvedCase>();
            Observation dawn = run.Observe();
            RandomStream luck = RandomStream.Create(run.StateHash(), 79);
            while (run.Observe().Desk is { } desk && desk.PassengersCalled < desk.PassengersOnTrain)
            {
                Situation situation = Call(run, out IReadOnlyList<Finding> findings);
                DeskView now = run.Observe().Desk;
                List<Finding> cited = CaseSolver.ChooseCitations(findings, CaseReader.StampsInOrder(now));
                cited.ForEach(f => CaseSolver.Do(run, new Cite(f.Wrong, f.Against)));
                if (_claims != ClaimHabit.Honest)
                {
                    foreach (ClaimGuess claim in Guess(now, luck))
                    {
                        CaseSolver.Do(run, new Cite(claim.First, claim.Second));
                    }
                }

                // A situation that no lesson had is rare. The free look decides then.
                Verdict stamp = _bestStamp.TryGetValue(situation, out Verdict best) ? best : situation.Seen;
                CaseResult result = CaseSolver.Do(run, new Stamp(stamp)).Events.OfType<PassengerStamped>().Single().Result;
                cases.Add(new SolvedCase(dawn.Day, now.Passenger!.Bag.ModelId, findings, cited, _hints.HasFlag(Hints.Papers) ? 2 : 0,
                    desk.Pressure - now.Pressure, stamp, result, null));
            }

            return cases;
        }

        private void Watch(Simulation run, List<Lesson> learned)
        {
            while (run.Observe().Desk is { } desk && desk.PassengersCalled < desk.PassengersOnTrain)
            {
                Situation situation = Call(run, out _);
                List<ClaimGuess> claims = _claims == ClaimHabit.BestOdds || _claims == ClaimHabit.BestSingle ? ClaimGuess.AllFor(run.Observe().Desk) : new List<ClaimGuess>();
                CaseResult result = CaseSolver.Do(run, new Stamp(Verdict.Pass)).Events.OfType<PassengerStamped>().Single().Result;
                learned.Add(new Lesson(situation, result.RightVerdict,
                    claims.Where(c => result.Tells.Any(t => t.Suit == c.Suit))
                        .Select(c => (c.Shape, result.Tells.Any(t => t.IsProvenBy(c.First, c.Second)))).ToList()));
            }
        }

        /// <summary>Calls the next passenger and takes in what this guesser goes by.</summary>
        private Situation Call(Simulation run, out IReadOnlyList<Finding> findings)
        {
            DeskView desk = run.Observe().Desk;
            CaseSolver.Do(run, new CallNextPassenger());
            DeskView now = run.Observe().Desk;
            findings = _hints.HasFlag(Hints.Papers) ? CaseReader.Read(now, _catalogue) : Array.Empty<Finding>();
            string tally = _hints.HasFlag(Hints.Tally) && now.Passenger!.WasCounted ? string.Join("/", desk.Tally!.Rows.Select(r => r.Left)) : "";
            return new Situation(desk.PassengersOnTrain - desk.PassengersCalled, tally, CaseSolver.StampFor(findings, CaseReader.StampsInOrder(now)));
        }

        private IEnumerable<ClaimGuess> Guess(DeskView desk, RandomStream luck)
        {
            List<ClaimGuess> open = ClaimGuess.AllFor(desk).Where(c => LeftWith(c.Suit) > 0).ToList();
            if (_claims != ClaimHabit.Random)
            {
                return open.OrderByDescending(c => _odds.GetValueOrDefault(c.Shape) * LeftWith(c.Suit)).Take(_claims == ClaimHabit.BestSingle ? 1 : MostClaims).ToList();
            }

            var chosen = new List<ClaimGuess>();
            while (chosen.Count < MostClaims && open.Count > 0)
            {
                int index = luck.Range(0, open.Count);
                chosen.Add(open[index]);
                open.RemoveAt(index);
            }

            return chosen;

            // Whoever got on after the count can have any kind of trouble.
            int LeftWith(Suit suit) => !desk.Passenger!.WasCounted ? 1 : desk.Tally!.Rows.Single(r => r.Suit == suit).Left;
        }

        /// <summary>All that a guesser knows when it stamps.</summary>
        private readonly struct Situation : IEquatable<Situation>
        {
            private readonly (int Left, string Tally, Verdict Seen) _all;

            /// <param name="left">People whose case is open, with the one at the desk.</param>
            /// <param name="tally">Empty when it does not look at it.</param>
            /// <param name="seen">What the free look calls for.</param>
            public Situation(int left, string tally, Verdict seen)
            {
                _all = (left, tally, seen);
            }

            public Verdict Seen => _all.Seen;

            public bool Equals(Situation other) => _all.Equals(other._all);

            public override bool Equals(object? obj) => obj is Situation other && Equals(other);

            public override int GetHashCode() => _all.GetHashCode();
        }

        private sealed class Lesson
        {
            public Lesson(Situation situation, Verdict right, List<((FactSource, FactField, FactSource?, FactField?) Shape, bool IsTrue)> claims)
            {
                Situation = situation;
                Right = right;
                Claims = claims;
            }

            public Situation Situation { get; }

            public Verdict Right { get; }

            public List<((FactSource, FactField, FactSource?, FactField?) Shape, bool IsTrue)> Claims { get; }
        }
    }
}
