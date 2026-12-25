#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Debugging;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Rules;

namespace Halt.Debugging
{
    /// <summary>
    /// Understands typed lines such as "jump 3 board" and turns them into commands. The menu, the
    /// terminal and the automatic tests all use it, so they can all do the same.
    /// </summary>
    public sealed class DebugConsole
    {
        private const int MostFlapsAtOnce = 20;

        private static readonly (string Name, Phase Phase)[] Places =
        {
            ("dawn", Phase.Dawn), ("train", Phase.Train), ("board", Phase.Board), ("evening", Phase.DayOver), ("end", Phase.RunOver),
        };

        private readonly IDebugTarget _target;
        private readonly GameText _text;
        private readonly GameRules _rules;
        private readonly Func<ulong> _newSeed;
        private readonly SortedDictionary<string, DebugCommand> _commands = new SortedDictionary<string, DebugCommand>(StringComparer.Ordinal);

        /// <param name="newSeed">Makes the seed of a run for which nobody typed one.</param>
        public DebugConsole(IDebugTarget target, GameText text, GameRules rules, Func<ulong> newSeed)
        {
            _target = target;
            _text = text;
            _rules = rules;
            _newSeed = newSeed;
            Add(new DebugCommand("help", "[command]", "Lists the commands.", Help));
            Add(new DebugCommand("state", "", "Says which run this is and where it stands.", _ => DebugReply.Done(Where())));
            Add(new DebugCommand("run", "[seed]", "Starts a test run.", words => StartRun(words, isFirstRun: false)));
            Add(new DebugCommand("first-run", "[seed]", "Starts a test run like the very first one of a player.", words => StartRun(words, isFirstRun: true)));
            Add(new DebugCommand("leave", "", "Goes back to the real run.", _ =>
                _target.ReturnToRealRun() ? DebugReply.Done("Back in the real run. " + Where()) : DebugReply.Failed("This is the real run.")));
            Add(new DebugCommand("resume", "", "Opens the last test run again.", _ =>
                _target.OpenLastDebugRun() ? DebugReply.Done(Where()) : DebugReply.Failed("There is no test run to go back to.")));
            Add(new DebugCommand("jump", "[day] [dawn|train|board|evening|end]", "Goes to a day, a phase or both.", Jump));
            Add(new DebugCommand("next", "", "Goes on to the next phase by playing nothing more in this one.", _ => Next()));
            Add(new DebugCommand("pressure", "<0 to 999>", "Sets the Pressure.", SetPressureTo));
            Add(new DebugCommand("call", "", "Calls the next passenger, whatever Pressure is left.", _ => Call()));
            Add(new DebugCommand("skip", "", "Takes the passenger at the desk off the train.", _ => Try(new SkipPassenger(), "Skipped.")));
            Add(new DebugCommand("bring", "<type or fault>", "Brings somebody to the desk now. Without a word it lists what there is.", Bring));
            Add(new DebugCommand("truth", "[all]", "Shows what is really wrong with the passenger, or with everybody.", Truth));
            Add(new DebugCommand("solve", "", "Gives the passenger at the desk the right stamp with the right claims.", _ => Try(new StampRight(), "Stamped right.")));
            Add(new DebugCommand("finish", "[right]", "Sends the train off, now or after stamping everybody right.", Finish));
            Add(new DebugCommand("evidence", "<suit> <value> [how many]", "Gives Evidence.", GiveFlaps));
            Add(new DebugCommand("seal", "<id>", "Gives a seal. Without an id it lists them.", GiveSealTo));
            Add(new DebugCommand("unseal", "<id|all>", "Takes a seal away.", TakeSealAway));
            Add(new DebugCommand("win", "", "Ends today's Board with the Duty met.", _ => End(dutyMet: true)));
            Add(new DebugCommand("miss", "", "Ends today's Board with the Duty missed.", _ => End(dutyMet: false)));
        }

        public IEnumerable<DebugCommand> Commands => _commands.Values;

        private Observation Now => _target.Session.Observe();

        /// <summary>Adds something that only one target can do, such as the speed of the picture.</summary>
        public void Add(DebugCommand command) => _commands.Add(command.Name, command);

        /// <summary>Several commands can stand in one line with a semicolon between them. The first that fails ends it.</summary>
        public DebugReply Run(string line)
        {
            var answers = new List<string>();
            foreach (string part in line.Split(';'))
            {
                string[] words = part.ToLowerInvariant().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                {
                    continue;
                }

                DebugReply reply = _commands.TryGetValue(words[0], out DebugCommand? command)
                    ? command.Run(words.Skip(1).ToArray())
                    : DebugReply.Failed("There is no command \"" + words[0] + "\". Type help.");
                answers.Add(reply.Text);
                if (!reply.Worked)
                {
                    return DebugReply.Failed(string.Join("\n", answers));
                }
            }

            return DebugReply.Done(string.Join("\n", answers));
        }

        private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

        private static bool TryNumber(string word, out int number) => int.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out number);

        /// <summary>Every seal id starts with the same word, which nobody has to type.</summary>
        internal static string ShortId(string sealId) => sealId.Substring(sealId.IndexOf('.') + 1);

        private static bool IsCalled(string sealId, string word) => word == sealId || word == ShortId(sealId);

        private DebugReply Help(IReadOnlyList<string> words)
        {
            if (words.Count > 0 && _commands.TryGetValue(words[0], out DebugCommand? one))
            {
                return DebugReply.Done(LineFor(one));
            }

            return DebugReply.Done(string.Join("\n", _commands.Values.Select(LineFor)));

            static string LineFor(DebugCommand command) => (command.Name + " " + command.Arguments).TrimEnd() + ": " + command.Help;
        }

        private string Where()
        {
            Observation now = Now;
            return (_target.Session.IsDebugRun ? "Test run" : "Real run") + ", seed " + _target.Session.Seed.ToString(CultureInfo.InvariantCulture) + ". Day " + Text(now.Day) + ", " +
                _text.NameOf(now.Phase) + ". Pressure " + Text(now.Desk.Pressure) + ", passenger " + Text(now.Desk.PassengersCalled) + " of " + Text(now.Desk.PassengersOnTrain) +
                ", Evidence " + Text(now.Flaps.Evidence.Count) + ", seals " + Text(now.Board.Rack.Count) + ". Score " + Text(now.Board.Total.Value) + " of " + Text(now.Board.Duty) + ".";
        }

        private DebugReply StartRun(IReadOnlyList<string> words, bool isFirstRun)
        {
            ulong seed = 0;
            if (words.Count > 0 && !ulong.TryParse(words[0], NumberStyles.None, CultureInfo.InvariantCulture, out seed))
            {
                return DebugReply.Failed("A seed is a whole number.");
            }

            _target.StartRun(words.Count > 0 ? seed : _newSeed(), isFirstRun);
            return DebugReply.Done(Where());
        }

        private DebugReply Jump(IReadOnlyList<string> words)
        {
            int day = Now.Day;
            Phase phase = Phase.Dawn;
            if (words.Count == 0)
            {
                return DebugReply.Failed("Say a day, a phase or both, such as: jump 3 board");
            }

            foreach (string word in words)
            {
                int place = Array.FindIndex(Places, p => p.Name == word);
                if (place >= 0)
                {
                    phase = Places[place].Phase;
                }
                else if (!TryNumber(word, out day) || day < 1 || day > RunLayout.Days)
                {
                    return DebugReply.Failed("\"" + word + "\" is no day from 1 to " + Text(RunLayout.Days) + " and no phase.");
                }
            }

            return Go(day, phase);
        }

        private DebugReply Go(int day, Phase phase)
        {
            DebugReply reply = Try(new JumpTo(day, phase), "");
            return reply.Worked ? DebugReply.Done(Where()) : reply;
        }

        private DebugReply Next()
        {
            _target.CopyRun();
            switch (Now.Phase)
            {
                case Phase.Dawn:
                    return Go(new OpenPlatform());
                case Phase.Train:
                    return Go(new SendTrain());
                case Phase.Board:
                    if (Now.Board.Stage != BoardStage.Closed)
                    {
                        DebugReply closed = Try(new CloseBoard(Now.Board.DutyMet), "");
                        if (!closed.Worked)
                        {
                            return closed;
                        }
                    }

                    return Go(new LeaveBoard());
                case Phase.DayOver:
                    return Go(new EndDay());
                default:
                    return DebugReply.Failed("The run is over.");
            }

            DebugReply Go(Command command)
            {
                DebugReply reply = Try(command, "");
                return reply.Worked ? DebugReply.Done(Where()) : reply;
            }
        }

        private DebugReply SetPressureTo(IReadOnlyList<string> words) => words.Count == 1 && TryNumber(words[0], out int pressure) && pressure <= SetPressure.Most
            ? Try(new SetPressure(pressure), "Pressure is " + Text(pressure) + ".")
            : DebugReply.Failed("Say a number from 0 to " + Text(SetPressure.Most) + ".");

        private DebugReply Call()
        {
            _target.CopyRun();
            DeskView desk = Now.Desk;
            if (Now.Phase == Phase.Train && desk.Passenger == null && desk.Pressure < desk.Costs.Call)
            {
                DebugReply filled = Try(new SetPressure(desk.Costs.Call), "");
                if (!filled.Worked)
                {
                    return filled;
                }
            }

            DebugReply called = Try(new CallNextPassenger(), "");
            return called.Worked ? DebugReply.Done(_target.Session.Truth()[Now.Desk.PassengersCalled - 1].Case.Name + " steps up.") : called;
        }

        private DebugReply Bring(IReadOnlyList<string> words)
        {
            BringPassenger? wanted = words.Count == 1 ? WantedPerson(words[0]) : null;
            if (wanted == null)
            {
                return DebugReply.Failed(
                    "Types: " + string.Join(", ", DebugMenu.Names<PassengerType>().Select(type => DebugMenu.Key(type))) +
                    "\nFaults: " + string.Join(", ", DebugMenu.Names<TellKind>().Select(fault => DebugMenu.Key(fault))));
            }

            _target.CopyRun();
            if (Now.Phase != Phase.Train)
            {
                DebugReply jumped = Go(Now.Day, Phase.Train);
                if (!jumped.Worked)
                {
                    return jumped;
                }
            }

            DebugReply brought = Try(wanted, "");
            if (brought.Worked && Now.Desk.Passenger != null)
            {
                brought = Try(new SkipPassenger(), "");
            }

            return brought.Worked ? Call() : brought;
        }

        private static BringPassenger? WantedPerson(string word)
        {
            foreach (PassengerType type in DebugMenu.Names<PassengerType>())
            {
                if (DebugMenu.Key(type) == word)
                {
                    return new BringPassenger(type);
                }
            }

            foreach (TellKind fault in DebugMenu.Names<TellKind>())
            {
                if (DebugMenu.Key(fault) == word)
                {
                    return BringPassenger.With(fault);
                }
            }

            return null;
        }

        private DebugReply Truth(IReadOnlyList<string> words)
        {
            // Whoever has seen the truth has no real run any more.
            _target.CopyRun();
            IReadOnlyList<PassengerTruth> all = _target.Session.Truth();
            if (all.Count == 0)
            {
                return DebugReply.Failed("There is no train today yet.");
            }

            bool wantsAll = words.Count > 0 && words[0] == "all";
            var answer = new StringBuilder();
            for (int i = 0; i < all.Count; i++)
            {
                if (wantsAll || Now.Desk.Passenger == null || all[i].Place == PassengerPlace.AtTheDesk)
                {
                    Describe(i + 1, all[i], answer);
                }
            }

            return DebugReply.Done(answer.ToString().TrimEnd());
        }

        private void Describe(int number, PassengerTruth truth, StringBuilder answer)
        {
            string place = truth.Place == PassengerPlace.AtTheDesk ? ", at the desk" : truth.Place == PassengerPlace.Closed ? ", closed" : "";
            answer.Append(Text(number)).Append(". ").Append(truth.Case.Name).Append(place).Append(": ").Append(_text.NameOf(truth.Case.Type))
                .Append(", right stamp ").Append(_text.NameOf(truth.Case.RightVerdict)).Append(".\n");
            foreach (CaseFinding finding in _text.Summary(truth.Case).Findings)
            {
                answer.Append("   ").Append(finding.Name).Append(": ").Append(finding.What).Append('\n');
            }
        }

        private DebugReply Finish(IReadOnlyList<string> words)
        {
            Command command = words.Count > 0 && words[0] == "right" ? new FinishTrainRight() : (Command)new SendTrain();
            DebugReply reply = Try(command, "");
            return reply.Worked ? DebugReply.Done(Where()) : reply;
        }

        private DebugReply GiveFlaps(IReadOnlyList<string> words)
        {
            int count = 1;
            int suitAt = words.Count == 0 ? -1 : Array.FindIndex(DebugMenu.Names<Suit>().ToArray(), suit => suit != Suit.Soot && DebugMenu.Key(suit) == words[0]);
            if (suitAt < 0 || words.Count < 2 || !TryNumber(words[1], out int value) || value < 1 || value > GiveEvidence.HighestValue ||
                (words.Count > 2 && (!TryNumber(words[2], out count) || count < 1 || count > MostFlapsAtOnce)))
            {
                return DebugReply.Failed("Say it like this: evidence goods 9, or evidence goods 9 3 for three of them.");
            }

            Suit chosen = DebugMenu.Names<Suit>().ElementAt(suitAt);
            for (int i = 0; i < count; i++)
            {
                DebugReply given = Try(new GiveEvidence(chosen, value), "");
                if (!given.Worked)
                {
                    return given;
                }
            }

            return DebugReply.Done("Evidence: " + string.Join(", ", Now.Flaps.Evidence.Select(flap => _text.NameOf(flap))) + ".");
        }

        private DebugReply GiveSealTo(IReadOnlyList<string> words)
        {
            SealDefinition? seal = words.Count == 0 ? null : _rules.Seals.FirstOrDefault(s => IsCalled(s.Id, words[0]));
            if (seal == null)
            {
                return DebugReply.Failed("Seals: " + string.Join(", ", _rules.Seals.Select(s => ShortId(s.Id))));
            }

            IReadOnlyList<SealDefinition> rack = Now.Board.Rack;
            return rack.Any(s => s.Id == seal.Id) ? DebugReply.Failed(seal.Name + " is on the rack already.")
                : rack.Count >= _rules.Board.RackSlots ? DebugReply.Failed("The rack is full. Take one away with unseal.")
                : Try(new GiveSeal(seal.Id), seal.Name + ": " + seal.Text);
        }

        private DebugReply TakeSealAway(IReadOnlyList<string> words)
        {
            string[] gone = Now.Board.Rack.Select(seal => seal.Id).Where(id => words.Count > 0 && (words[0] == "all" || IsCalled(id, words[0]))).ToArray();
            foreach (string id in gone)
            {
                DebugReply reply = Try(new RemoveSeal(id), "");
                if (!reply.Worked)
                {
                    return reply;
                }
            }

            return gone.Length > 0 ? DebugReply.Done("Taken away: " + string.Join(", ", gone.Select(ShortId)) + ".") : DebugReply.Failed("No such seal is on the rack.");
        }

        private DebugReply End(bool dutyMet)
        {
            _target.CopyRun();
            if (Now.Phase != Phase.Board || Now.Board.Stage == BoardStage.Closed)
            {
                DebugReply there = Now.Phase == Phase.Train ? Try(new SendTrain(), "") : Go(Now.Day, Phase.Board);
                if (!there.Worked)
                {
                    return there;
                }
            }

            DebugReply reply = Try(new CloseBoard(dutyMet), "");
            return reply.Worked ? DebugReply.Done(Where()) : reply;
        }

        /// <summary>Every command goes through here, so none can ever reach a real run.</summary>
        private DebugReply Try(Command command, string done)
        {
            _target.CopyRun();
            CommandResult result = _target.Do(command);
            return result.Accepted ? DebugReply.Done(done) : DebugReply.Failed(_text.Refusal(result.Rejection));
        }
    }
}
