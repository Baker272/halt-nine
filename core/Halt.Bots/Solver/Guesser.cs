#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;
using Halt.Core.Rules;

namespace Halt.Bots.Solver
{
    /// <summary>What a guesser goes by, beside the number of people who are left.</summary>
    [Flags]
    public enum Hints
    {
        None = 0,

        /// <summary>The conductor's tally.</summary>
        Tally = 1,

        /// <summary>Papers and story, which are free to look at.</summary>
        Papers = 2,
    }

    /// <summary>
    /// Never spends Pressure on a tool and stamps what is most often right in its situation. It learned that from
    /// thousands of other trains, so no player who knows only this much can stamp better. It shows
    /// what the tally alone is worth.
    /// </summary>
    public sealed class Guesser : IDeskPlayer
    {
        /// <summary>Far from the seeds that reports play, so that it never knows a train beforehand.</summary>
        private const ulong FirstLesson = 1_000_000;

        private static readonly Verdict[] Stamps = { Verdict.Pass, Verdict.Refuse, Verdict.Detain };

        private readonly Catalogue _catalogue;
        private readonly Hints _hints;
        private readonly Dictionary<Situation, Verdict> _best;

        private Guesser(Catalogue catalogue, Hints hints, Dictionary<Situation, Verdict> best)
        {
            _catalogue = catalogue;
            _hints = hints;
            _best = best;
        }

        /// <summary>Learns from the first days of that many runs with the same options.</summary>
        public static Guesser Taught(GameRules rules, int runs, int days, RunOptions options, Hints hints)
        {
            var catalogue = new Catalogue(rules);
            Dictionary<Situation, Verdict> best = Enumerable.Range(0, runs).AsParallel().SelectMany(lesson =>
            {
                var seen = new List<(Situation Situation, Verdict Right)>();
                Simulation run = Simulation.StartRun(FirstLesson + (ulong)lesson, rules, options);
                FairnessAudit.PlayDays(run, days, train => PlayTrain(train, catalogue, hints, (situation, _) => Verdict.Pass, (situation, solved) =>
                    seen.Add((situation, solved.Result.RightVerdict))));
                return seen;
            }).GroupBy(s => s.Situation).ToDictionary(g => g.Key, g => Stamps.OrderByDescending(stamp => g.Count(s => s.Right == stamp)).First());
            return new Guesser(catalogue, hints, best);
        }

        public IReadOnlyList<SolvedCase> PlayTrain(Simulation run)
        {
            var cases = new List<SolvedCase>();
            PlayTrain(run, _catalogue, _hints, Choose, (_, solved) => cases.Add(solved));
            return cases;
        }

        /// <summary>A situation that no lesson had is rare. The free look decides then.</summary>
        private Verdict Choose(Situation situation, Verdict seen) => _best.TryGetValue(situation, out Verdict stamp) ? stamp : seen;

        private static void PlayTrain(
            Simulation run, Catalogue catalogue, Hints hints, Func<Situation, Verdict, Verdict> choose, Action<Situation, SolvedCase> closed)
        {
            for (DeskView desk = run.Observe().Desk; desk.PassengersCalled < desk.PassengersOnTrain; desk = run.Observe().Desk)
            {
                int left = desk.PassengersOnTrain - desk.PassengersCalled;
                TrainTally tally = hints.HasFlag(Hints.Tally) ? TrainTally.Of(run) : default;
                CaseSolver.Do(run, new CallNextPassenger());
                Observation now = run.Observe();
                IReadOnlyList<Finding> findings = hints.HasFlag(Hints.Papers) ? CaseReader.Read(now.Desk, catalogue) : Array.Empty<Finding>();
                List<Verdict> order = CaseReader.StampsInOrder(now.Desk);
                Verdict seen = CaseSolver.StampFor(findings, order);
                var situation = new Situation(left, tally, seen);
                List<Finding> cited = CaseSolver.ChooseCitations(findings, order);
                cited.ForEach(f => CaseSolver.Do(run, new Cite(f.Wrong, f.Against)));
                Verdict stamp = choose(situation, seen);
                CaseResult result = CaseSolver.Do(run, new Stamp(stamp)).Events.OfType<PassengerStamped>().Single().Result;
                closed(situation, new SolvedCase(now.Day, now.Desk.Passenger!.Bag.ModelId, findings, cited, hints.HasFlag(Hints.Papers) ? 2 : 0,
                    desk.Pressure - now.Desk.Pressure, stamp, result, null));
            }
        }

        /// <summary>All that a guesser knows when it stamps.</summary>
        private readonly struct Situation : IEquatable<Situation>
        {
            private readonly (int Left, int Papers, int Goods, int Words, Verdict Seen) _all;

            public Situation(int left, TrainTally tally, Verdict seen)
            {
                _all = (left, tally.Papers, tally.Goods, tally.Words, seen);
            }

            public bool Equals(Situation other) => _all.Equals(other._all);

            public override bool Equals(object? obj) => obj is Situation other && Equals(other);

            public override int GetHashCode() => _all.GetHashCode();
        }
    }
}
