#nullable enable
using System;
using System.Globalization;
using System.IO;
using Halt.Content;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Events;
using Halt.Core.Saves;

namespace Halt.Cli
{
    /// <summary>Plays and checks the game in a terminal.</summary>
    internal static class Program
    {
        private const string Usage =
            "halt play [--seed <number>]     play in the terminal\n" +
            "halt replay-check               prove that this machine plays the fixed run correctly\n" +
            "halt check-content              load all content and list every mistake\n" +
            "halt pack-content <file>        write all content into one file for the Unity build\n";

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

            GameSession session = GameSession.Start(seed, LoadContent().Rules);
            Console.WriteLine("Seed " + seed + ". Day " + session.State.Day + ". " +
                session.State.Train.CaseSeeds.Count + " passengers, " + session.State.Train.Pressure + " Pressure.");
            Console.WriteLine("Commands: call, quit");
            while (true)
            {
                Console.Write("> ");
                switch (Console.ReadLine()?.Trim())
                {
                    case "call":
                        Show(session.Execute(new CallNextPassenger()));
                        break;
                    case "quit":
                    case null:
                        Console.WriteLine("State " + Hex(session.StateHash()));
                        return 0;
                    default:
                        Console.WriteLine("Commands: call, quit");
                        break;
                }
            }
        }

        private static void Show(CommandResult result)
        {
            if (!result.Accepted)
            {
                Console.WriteLine("Not allowed: " + result.Rejection);
            }

            foreach (GameEvent gameEvent in result.Events)
            {
                switch (gameEvent)
                {
                    case PassengerCalled called:
                        Console.WriteLine("Passenger " + called.Number + " steps up. Case " + Hex(called.CaseSeed) + ". " +
                            called.PressureLeft + " Pressure left.");
                        break;
                    default:
                        throw new InvalidOperationException("Nothing shows " + gameEvent.GetType().Name + ".");
                }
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
            Console.WriteLine("Content is valid: " + content.Seals.Count + " seals, " + content.Strings.Count +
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
