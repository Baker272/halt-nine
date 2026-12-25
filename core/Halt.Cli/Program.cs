#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;

namespace Halt.Cli
{
    /// <summary>Plays and checks the game in a terminal.</summary>
    internal static class Program
    {
        private const string Usage =
            "halt play [--first-run] [--seed <number>]\n" +
            "                                play in the terminal, as a player's very first run if you say so\n" +
            "halt replay-check               prove that this machine plays the fixed run correctly\n" +
            "halt board-report [<days>]      let bots play the first three Duties and print how often they win\n" +
            "halt variety-report [<runs>]    print how often each tell appears and how many cases look alike\n" +
            "halt case-report [<cases>]      let the solver judge passengers and list every case that is not fair\n" +
            "halt first-days [<days>]        let the solver judge the first days of first runs in the same way\n" +
            "halt theme-report [<cases>]     check for each day theme that it is fair and that careful smugglers fit in with it\n" +
            "halt tally-report [<runs>]      show what the conductor's tally and the pay for a stamp do to different players\n" +
            "halt duty-report [<runs>]       show how often the first Duties are met with the Evidence of real days at the desk\n" +
            "halt line-report [<runs>]       show how far one simple line gets at the Board, beside bots that think\n" +
            "halt choice-report [--first-run] [<runs>]\n" +
            "                                show whether choices at the desk and the Board change how many Duties are met\n" +
            "halt check-content              load all content and list every mistake\n" +
            "halt pack-content <file>        write all content into one file for the Unity build\n"
#if HALT_DEBUG
            + "halt debug [<line>...]          run lines of the debug console, or type them when there are none\n"
#endif
            ;

        private const int DefaultReportDays = 400;
        private const int DefaultReportRuns = 200;
        private const int DefaultReportCases = 10_000;
        private const int DefaultThemeCases = 10_000;
        private const int DefaultFirstDays = 1_000;
        private const int DefaultTallyRuns = 100;
        private const int DefaultLineRuns = 300;
        private const int DefaultDutyRuns = 400;
        private const int DefaultChoiceRuns = 800;
        private const int FirstDaysPerRun = 10;

        private static int Main(string[] args)
        {
            try
            {
                switch (args.Length > 0 ? args[0] : "")
                {
                    case "play":
                        return Play(args);
                    case "replay-check":
                        return CheckReplay();
                    case "board-report" when args.Length == 1:
                        BoardReport.Print(LoadContent().Rules, DefaultReportDays);
                        return 0;
                    case "board-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int days) && days > 0:
                        BoardReport.Print(LoadContent().Rules, days);
                        return 0;
                    case "variety-report" when args.Length == 1:
                        VarietyReport.Print(LoadContent().Rules, DefaultReportRuns);
                        return 0;
                    case "variety-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int runs) && runs > 0:
                        VarietyReport.Print(LoadContent().Rules, runs);
                        return 0;
                    case "case-report" when args.Length == 1:
                        return CaseReport.Print(LoadContent().Rules, DefaultReportCases) ? 0 : 1;
                    case "case-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int cases) && cases > 0:
                        return CaseReport.Print(LoadContent().Rules, cases) ? 0 : 1;
                    case "first-days" when args.Length == 1:
                        return CaseReport.PrintFirstDays(LoadContent().Rules, DefaultFirstDays) ? 0 : 1;
                    case "first-days" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int firstDays) && firstDays > 0:
                        return CaseReport.PrintFirstDays(LoadContent().Rules, firstDays) ? 0 : 1;
                    case "theme-report" when args.Length == 1:
                        return ThemeReport.Print(LoadContent().Rules, DefaultThemeCases) ? 0 : 1;
                    case "theme-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int themeCases) && themeCases >= 1_000:
                        return ThemeReport.Print(LoadContent().Rules, themeCases) ? 0 : 1;
                    case "tally-report" when args.Length == 1:
                        return PrintTally(DefaultTallyRuns);
                    case "tally-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int tallyRuns) && tallyRuns > 0:
                        return PrintTally(tallyRuns);
                    case "duty-report" when args.Length == 1:
                        return PrintDuties(DefaultDutyRuns);
                    case "duty-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int dutyRuns) && dutyRuns > 0:
                        return PrintDuties(dutyRuns);
                    case "line-report" when args.Length == 1:
                        LineReport.Print(LoadContent().Rules, DefaultLineRuns);
                        return 0;
                    case "line-report" when args.Length == 2 && int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out int lineRuns) && lineRuns >= 10:
                        LineReport.Print(LoadContent().Rules, lineRuns);
                        return 0;
                    case "choice-report":
                        bool isFirstRun = args.Length > 1 && args[1] == "--first-run";
                        string[] rest = args.Skip(isFirstRun ? 2 : 1).ToArray();
                        int choiceRuns = DefaultChoiceRuns;
                        if (rest.Length > 1 || (rest.Length == 1 && (!int.TryParse(rest[0], NumberStyles.None, CultureInfo.InvariantCulture, out choiceRuns) || choiceRuns < 2)))
                        {
                            goto default;
                        }

                        ChoiceReport.Print(LoadContent().Rules, choiceRuns, isFirstRun);
                        return 0;
                    case "check-content":
                        return CheckContent();
                    case "pack-content" when args.Length == 2:
                        return PackContent(args[1]);
#if HALT_DEBUG
                    case "debug":
                        return DebugTerminal.Run(LoadContent(), args.Skip(1).ToArray());
#endif
                    default:
                        Console.Error.Write(Usage);
                        return 2;
                }
            }
            catch (ContentException e)
            {
                Console.Error.WriteLine(e.Message);
                Console.Error.WriteLine(e.Problems.Count + " mistakes in content.");
                return 1;
            }
        }

        /// <summary>Whole runs first, and then as many first days of first runs times <see cref="FirstDaysPerRun"/>.</summary>
        private static int PrintTally(int runs)
        {
            GameRules rules = LoadContent().Rules;
            Console.WriteLine("## Whole runs\n");
            TallyReport.Print(rules, runs, isFirstDay: false);
            Console.WriteLine("## The first day of first runs\n");
            TallyReport.Print(rules, runs * FirstDaysPerRun, isFirstDay: true);
            return 0;
        }

        private static int PrintDuties(int runs)
        {
            GameRules rules = LoadContent().Rules;
            foreach (bool isFirstRun in new[] { false, true })
            {
                Console.WriteLine(isFirstRun ? "## A player's very first run\n" : "## Any other run\n");
                TallyReport.PrintDuties(rules, runs, isFirstRun);
            }

            return 0;
        }

        private static int Play(string[] args)
        {
            ulong seed = 9;
            bool isFirstRun = args.Contains("--first-run");
            args = args.Where(arg => arg != "--first-run").ToArray();
            if (args.Length != 1 &&
                !(args.Length == 3 && args[1] == "--seed" && ulong.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out seed)))
            {
                Console.Error.Write(Usage);
                return 2;
            }

            GameContent content = LoadContent();
            GameSession session = GameSession.Start(seed, content.Rules, new RunOptions(isFirstRun));
            var text = new GameText(content);
            var desk = new DeskConsole(text);
            var board = new BoardConsole(text);
            Console.WriteLine("Seed " + seed + ".");
            while (true)
            {
                ShowWhere(session, text, desk, board);
                IReadOnlyList<Command> legal = session.LegalCommands();
                Console.Write("Type a command (" + string.Join(", ", legal.Select(NameOf).Distinct()) + "), look, rules or quit > ");
                string? line = Console.ReadLine()?.Trim();
                if (line == "rules")
                {
                    desk.ShowRulebook(session.Observe());
                    continue;
                }

                if (line == "look")
                {
                    desk.LookAgain();
                    continue;
                }

                if (line == null || line == "quit")
                {
                    Console.WriteLine();
                    Console.WriteLine("State " + Hex(session.StateHash()));
                    return 0;
                }

                Command? command = desk.Parse(line, session.Observe()) ?? BoardConsole.Parse(line) ?? legal.FirstOrDefault(c => string.Equals(NameOf(c), line, StringComparison.OrdinalIgnoreCase));
                if (command == null)
                {
                    Console.WriteLine(DeskConsole.WhyNot(line, session.Observe()) ?? BoardConsole.WhyNot(line) ?? "There is no command \"" + line + "\". The list below has all that are possible now.");
                    continue;
                }

                CommandResult result = session.Execute(command);
                if (!result.Accepted)
                {
                    Console.WriteLine(text.Refusal(result.Rejection));
                    if (command is Stamp stamp && result.Rejection == Rejection.StampNotInUse)
                    {
                        Console.WriteLine(text.WhyNotInUse(stamp.Verdict));
                    }
                }

                foreach (GameEvent gameEvent in result.Events)
                {
                    if (!desk.Show(gameEvent, session.Observe()))
                    {
                        board.Show(gameEvent);
                    }
                }
            }
        }

        private static string NameOf(Command command) => DeskConsole.HelpFor(command) ?? BoardConsole.HelpFor(command) ?? command.GetType().Name;

        private static void ShowWhere(GameSession session, GameText text, DeskConsole desk, BoardConsole board)
        {
            Observation now = session.Observe();
            Console.WriteLine();
            Console.WriteLine("Day " + now.Day + ", " + text.NameOf(now.Phase) + ". " + now.Desk.PassengersCalled + " of " +
                now.Desk.PassengersOnTrain + " passengers called, " + now.Desk.Pressure + " Pressure.");
            if (now.Phase == Phase.Train)
            {
                Console.WriteLine(text.Tally(now.Desk.Tally!));
            }

            desk.Show(now);
            if (now.Phase == Phase.Dawn)
            {
                board.ShowOffer(now.Board);
            }

            if (now.Phase == Phase.Board)
            {
                board.Show(now);
            }

            foreach (TextLine line in text.HintFor(now)?.Lines ?? Array.Empty<TextLine>())
            {
                Console.WriteLine("? " + line);
            }
        }

        private static int CheckReplay()
        {
            ulong actual = ReplayCheck.Run();
            bool same = actual == ReplayCheck.ExpectedHash;
            Console.WriteLine((same ? "Same run: " : "DIFFERENT RUN: ") + Hex(actual) + ", expected " + Hex(ReplayCheck.ExpectedHash));
            return same ? 0 : 1;
        }

        private static int CheckContent()
        {
            GameContent content = LoadContent();
            Console.WriteLine("Content is valid: " + content.Rules.Seals.Count + " seals, " + content.Strings.Count +
                " texts. Hash " + Hex(content.Rules.ContentHash));
            return 0;
        }

        private static int PackContent(string target)
        {
            LoadContent();
            File.WriteAllBytes(target, ContentPack.Pack(ContentPack.ReadFolder(ContentFolder())));
            return 0;
        }

        private static GameContent LoadContent() => ContentLoader.Load(ContentPack.ReadFolder(ContentFolder()));

        /// <summary>Looks for the repository's content folder from here upward.</summary>
        private static string ContentFolder()
        {
            for (DirectoryInfo? folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
            {
                string candidate = Path.Combine(folder.FullName, "content");
                if (File.Exists(Path.Combine(candidate, "rules", "desk.json")))
                {
                    return candidate;
                }
            }

            throw new DirectoryNotFoundException("Run this from inside the repository.");
        }

        private static string Hex(ulong value) => value.ToString("x16", CultureInfo.InvariantCulture);
    }
}
