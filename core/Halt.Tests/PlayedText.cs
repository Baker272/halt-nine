#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Randomness;
using Xunit;

namespace Halt.Tests
{
    /// <summary>
    /// Plays whole runs with random commands and asks <see cref="GameText"/> for everything that a
    /// screen would show on the way. More than 2,000 passengers step up and get every kind of stamp.
    /// </summary>
    public sealed class PlayedText
    {
        private const int Runs = 24;

        /// <summary>Random commands for each passenger, before the stamp.</summary>
        private const int CommandsPerPassenger = 4;

        private static readonly Lazy<GameContent> Loaded = new Lazy<GameContent>(
            () => ContentLoader.Load(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content"))));

        private static readonly Lazy<GameText> LoadedText = new Lazy<GameText>(() => new GameText(Loaded.Value));

        public PlayedText()
        {
            Shown[] parts = Enumerable.Range(0, Runs).AsParallel().Select(seed => new Shown((ulong)seed)).ToArray();
            Spoken = parts.SelectMany(p => p.Spoken).ToList();
            Rules = parts.SelectMany(p => p.Rules).ToList();
            Others = parts.SelectMany(p => p.Others).ToList();
            Results = parts.SelectMany(p => p.Results).ToList();
            Events = new HashSet<Type>(parts.SelectMany(p => p.Events));
        }

        public static GameContent Content => Loaded.Value;

        public static GameText Text => LoadedText.Value;

        /// <summary>Everything passengers said, with the facts it had to hold.</summary>
        public IReadOnlyList<(TextLine Line, IReadOnlyList<Fact> Facts)> Spoken { get; }

        public IReadOnlyList<(TextLine Line, IReadOnlyList<Fact> Facts)> Rules { get; }

        /// <summary>Everything else that was shown.</summary>
        public IReadOnlyList<(TextLine Line, IReadOnlyList<Fact> Facts)> Others { get; }

        public IReadOnlyList<CaseResult> Results { get; }

        public HashSet<Type> Events { get; }

        private sealed class Shown
        {
            private readonly Simulation _run;
            private readonly RandomStream _choice;

            public Shown(ulong seed)
            {
                _run = Simulation.StartRun(seed, Content.Rules);
                _choice = RandomStream.Create(seed, 72);
                while (_run.Observe().Phase != Phase.RunOver)
                {
                    PlayDay();
                }
            }

            public List<(TextLine, IReadOnlyList<Fact>)> Spoken { get; } = new List<(TextLine, IReadOnlyList<Fact>)>();

            public List<(TextLine, IReadOnlyList<Fact>)> Rules { get; } = new List<(TextLine, IReadOnlyList<Fact>)>();

            public List<(TextLine, IReadOnlyList<Fact>)> Others { get; } = new List<(TextLine, IReadOnlyList<Fact>)>();

            public List<CaseResult> Results { get; } = new List<CaseResult>();

            public HashSet<Type> Events { get; } = new HashSet<Type>();

            private void PlayDay()
            {
                Observation dawn = _run.Observe();
                Show(Others, Text.Bulletin(dawn));
                foreach (Fact line in dawn.Desk.Rulebook)
                {
                    Rules.Add((Text.Rule(line), new[] { line }));
                }

                if (dawn.Board.Offer.Count > 0)
                {
                    Do(new TakeSeal(_choice.Range(0, dawn.Board.Offer.Count)));
                }

                Do(new OpenPlatform());

                // Every other day somebody is left on the train.
                int called = _run.Observe().Desk.PassengersOnTrain - (dawn.Day % 2);
                for (int i = 0; i < called; i++)
                {
                    PlayPassenger();
                }

                Do(new SendTrain());
                while (_run.Observe().Phase == Phase.Board)
                {
                    DoAny(_ => true);
                }

                Observation end = _run.Observe();
                Show(Others, Text.DayEnd(end));
                Show(Others, Text.WhatMattered(end).SelectMany(moment => moment.Lines));
                Results.AddRange(end.Desk.Results);
                foreach (CaseSummary summary in end.Desk.Results.Select(Text.Summary))
                {
                    Show(Others, summary.Earned.Append(summary.Headline).Concat(summary.Findings.Select(f => f.What)));
                    Show(Others, summary.Exhibit == null ? Array.Empty<TextLine>() : new[] { summary.Exhibit });
                    Show(Rules, summary.Findings.Select(f => f.Rule));
                }

                Do(new EndDay());
            }

            private void PlayPassenger()
            {
                Do(new CallNextPassenger());
                Observation now = _run.Observe();
                PassengerView person = now.Desk.Passenger!;
                Spoken.Add((Text.Greeting(now, person.PersonId), Array.Empty<Fact>()));
                IReadOnlyList<TextLine> statement = Text.Statement(now, person.PersonId, person.Statement);
                for (int i = 0; i < statement.Count; i++)
                {
                    Spoken.Add((statement[i], new[] { person.Statement[i] }));
                }

                for (int i = 0; i < CommandsPerPassenger; i++)
                {
                    DoAny(c => !(c is Stamp) && !(c is SendTrain));
                }

                person = _run.Observe().Desk.Passenger!;
                Others.AddRange(person.Facts.Select(fact => (Text.Detail(fact), (IReadOnlyList<Fact>)new[] { fact })));
                Spoken.AddRange(person.Questions.Select(q => (Text.Reply(now, person.PersonId, q.Answer), (IReadOnlyList<Fact>)new[] { q.Answer })));
                Verdict[] stamps = now.Desk.Stamps.Where(s => s.IsInUse).Select(s => s.Verdict).ToArray();
                Verdict stamp = stamps[_choice.Range(0, stamps.Length)];
                Do(new Stamp(stamp));
                Spoken.Add((Text.Reaction(now, person.PersonId, stamp), Array.Empty<Fact>()));
            }

            /// <summary>First picks the kind of command, because there are far more places to pin than anything else.</summary>
            private void DoAny(Func<Command, bool> wanted)
            {
                List<IGrouping<Type, Command>> kinds = _run.LegalCommands().Where(wanted).GroupBy(c => c.GetType()).ToList();
                if (kinds.Count > 0)
                {
                    List<Command> kind = kinds[_choice.Range(0, kinds.Count)].ToList();
                    Do(kind[_choice.Range(0, kind.Count)]);
                }
            }

            private void Do(Command command)
            {
                CommandResult result = _run.Execute(command);
                Assert.True(result.Accepted, command.GetType().Name + ": " + result.Rejection);
                foreach (GameEvent happened in result.Events)
                {
                    Events.Add(happened.GetType());
                    Show(Others, new[] { Text.Describe(happened) });
                    if (happened is PullScored scored)
                    {
                        Show(Others, scored.Result.Sheet.Steps.Select(Text.Describe));
                        Assert.All(scored.Result.Sheet.Steps, step => Assert.EndsWith(" = " + step.TotalAfter, Text.Maths(step)));
                    }
                }
            }

            private static void Show(List<(TextLine, IReadOnlyList<Fact>)> list, IEnumerable<TextLine> lines) =>
                list.AddRange(lines.Select(line => (line, (IReadOnlyList<Fact>)Array.Empty<Fact>())));
        }
    }
}
