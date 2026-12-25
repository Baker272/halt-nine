#nullable enable
using System;
using System.Globalization;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Events;

namespace Halt.Cli
{
    /// <summary>Shows and plays the Board in a terminal.</summary>
    internal sealed class BoardConsole
    {
        private const int StepWidth = 56;

        private readonly GameText _text;

        public BoardConsole(GameText text)
        {
            _text = text;
        }

        /// <summary>How to type a Board command. Null for commands of other areas.</summary>
        public static string? HelpFor(Command command) => command switch
        {
            Pin _ => "pin <evidence> <cell> <suit>",
            Unpin _ => "unpin <cell>",
            PullLever _ => "pull",
            SetLock _ => "lock <cell>, unlock <cell>",
            Reflip _ => "flip",
            ScoreBoard _ => "score",
            FileIntoPool _ => "file <evidence>",
            LeaveBoard _ => "leave",
            TakeSeal _ => "take <seal>",
            _ => null,
        };

        /// <summary>Null when the line is not a Board command.</summary>
        public static Command? Parse(string line)
        {
            string[] words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string name = words.Length > 0 ? words[0] : "";
            switch (words.Length)
            {
                case 1:
                    return name switch
                    {
                        "pull" => new PullLever(),
                        "flip" => new Reflip(),
                        "score" => new ScoreBoard(),
                        "leave" => new LeaveBoard(),
                        _ => null,
                    };
                case 2 when TryNumber(words[1], out int index):
                    return name switch
                    {
                        "unpin" => new Unpin(index),
                        "lock" => new SetLock(index, true),
                        "unlock" => new SetLock(index, false),
                        "file" => new FileIntoPool(index),
                        "take" => new TakeSeal(index),
                        _ => null,
                    };
                case 4 when name == "pin" && TryNumber(words[1], out int evidence) && TryNumber(words[2], out int cell) &&
                    Enum.TryParse(words[3], ignoreCase: true, out Suit suit):
                    return new Pin(evidence, cell, suit);
                default:
                    return null;
            }
        }

        /// <summary>What is wrong with a line that <see cref="Parse"/> could not read. Null when it is no Board command.</summary>
        public static string? WhyNot(string line)
        {
            string? usage = line.Split(' ')[0] switch
            {
                "pin" => "pin <evidence> <cell> <suit>. The suits are paper, goods, body, word and coin",
                "unpin" => "unpin <cell>",
                "lock" => "lock <cell>",
                "unlock" => "unlock <cell>",
                "file" => "file <evidence>",
                "take" => "take <seal>",
                _ => null,
            };
            return usage == null ? null : "Type it like this: " + usage + ". Everything but the suit is a number.";
        }

        public void ShowOffer(BoardView board)
        {
            for (int i = 0; i < board.Offer.Count; i++)
            {
                Console.WriteLine("  Seal " + i + ": " + board.Offer[i].Name + ". " + board.Offer[i].Text + " " + _text.Today(board.Offer[i]));
            }
        }

        public void Show(Observation now)
        {
            BoardView board = now.Board;
            Console.WriteLine("Duty " + board.Duty + ", scored " + board.Total + ". Pull " +
                Math.Min(board.Results.Count + 1, board.PullsAllowed) + " of " + board.PullsAllowed + ".");
            Console.WriteLine("  Re-flips: " + board.FreeReflipsLeft + " free, then " + board.ReflipPrice + " Pressure each. Pressure left: " + board.Pressure +
                ". Pins: up to " + board.PinsAllowed + ", Exhibits left: " + board.ExhibitsLeft + ".");
            foreach (SealDefinition seal in board.Rack)
            {
                Console.WriteLine("  " + seal.Name + ": " + seal.Text);
            }

            for (int row = 0; row < BoardGrid.Rows; row++)
            {
                Console.WriteLine("  " + string.Concat(board.Cells.Skip(row * BoardGrid.Columns).Take(BoardGrid.Columns)
                    .Select((cell, column) => Draw(BoardGrid.CellAt(row, column), cell).PadRight(16))).TrimEnd());
            }

            if (board.Preview != null)
            {
                Console.WriteLine("  Worth " + board.Preview.Total + " right now.");
            }

            if (now.Flaps.Evidence.Count > 0)
            {
                Console.WriteLine("  Evidence: " + string.Join(", ", now.Flaps.Evidence.Select((flap, i) => i + ": " + _text.NameOf(flap))));
                if (board.Stage == BoardStage.Closed)
                {
                    Console.WriteLine("  You may file one flap into your pool for good. " + _text.NameOf(GameWord.Pool) + ": " + _text.About(GameWord.Pool));
                }
            }
        }

        /// <summary>Prints what a Board event has to say, with the maths of a scored pull.</summary>
        public void Show(GameEvent gameEvent)
        {
            if (gameEvent is PullScored scored)
            {
                foreach (ScoreStep step in scored.Result.Sheet.Steps)
                {
                    string cells = step.Cells.Count == 0 ? "" : " (" + string.Join(" ", step.Cells) + ")";
                    Console.WriteLine("  " + (_text.Describe(step) + cells).PadRight(StepWidth) + _text.Maths(step));
                }
            }

            Console.WriteLine("  " + _text.Describe(gameEvent));
        }

        private string Draw(int cell, CellView view) =>
            cell + ":" + (view.Flap is { } flap ? _text.NameOf(flap) : "-") + (view.IsPinned ? " pin" : view.IsLocked ? " lock" : "");

        private static bool TryNumber(string text, out int number) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
