#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Commands;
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
            "halt play [--seed <number>]     play in the terminal\n" +
            "halt replay-check               prove that this machine plays the fixed run correctly\n" +
            "halt board-report [<days>]      let bots play the first three Duties and print how often they win\n" +
            "halt variety-report [<runs>]    print how often each tell appears and how many cases look alike\n" +
            "halt case-report [<cases>]      let the solver judge passengers and list every case that is not fair\n" +
            "halt check-content              load all content and list every mistake\n" +
            "halt pack-content <file>        write all content into one file for the Unity build\n";

        private const int DefaultReportDays = 400;
        private const int DefaultReportRuns = 200;
        private const int DefaultReportCases = 10_000;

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
                    case "check-content":
                        return CheckContent();
                    case "pack-content" when args.Length == 2:
                        return PackContent(args[1]);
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

        private static int Play(string[] args)
        {
            ulong seed = 9;
            if (args.Length != 1 &&
                !(args.Length == 3 && args[1] == "--seed" && ulong.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out seed)))
            {
                Console.Error.Write(Usage);
                return 2;
            }

            GameRules rules = LoadContent().Rules;
            GameSession session = GameSession.Start(seed, rules);
            var desk = new DeskConsole(rules.World);
            Console.WriteLine("Seed " + seed + ".");
            while (true)
            {
                ShowWhere(session, desk);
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
                    Console.WriteLine("That is not possible now.");
                    continue;
                }

                CommandResult result = session.Execute(command);
                if (!result.Accepted)
                {
                    Console.WriteLine("Not allowed: " + result.Rejection + ".");
                }

                foreach (GameEvent gameEvent in result.Events)
                {
                    Console.WriteLine("  " + Describe(gameEvent, desk));
                }
            }
        }

        private static string NameOf(Command command) => DeskConsole.HelpFor(command) ?? BoardConsole.HelpFor(command) ?? command.GetType().Name;

        private static void ShowWhere(GameSession session, DeskConsole desk)
        {
            Observation now = session.Observe();
            Console.WriteLine();
            Console.WriteLine("Day " + now.Day + ", " + now.Phase + ". " + now.Desk.PassengersCalled + " of " +
                now.Desk.PassengersOnTrain + " passengers called, " + now.Desk.Pressure + " Pressure.");
            if (now.Phase == Phase.Dawn)
            {
                BoardConsole.ShowOffer(now.Board);
            }

            desk.Show(now);
            if (now.Phase == Phase.Board)
            {
                BoardConsole.Show(now);
            }
        }

        private static string Describe(GameEvent gameEvent, DeskConsole desk) => gameEvent switch
        {
            PhaseStarted started => "Day " + started.Day + ": " + started.Phase + " starts.",
            _ => desk.Describe(gameEvent) ?? BoardConsole.Describe(gameEvent) ?? throw new InvalidOperationException("Nothing shows " + gameEvent.GetType().Name + "."),
        };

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
