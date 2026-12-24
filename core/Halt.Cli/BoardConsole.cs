#nullable enable
using System;
using System.Globalization;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Events;

namespace Halt.Cli
{
    /// <summary>Shows and plays the Board in a terminal.</summary>
    internal static class BoardConsole
    {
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

        public static void ShowOffer(BoardView board)
        {
            for (int i = 0; i < board.Offer.Count; i++)
            {
                Console.WriteLine("  Seal " + i + ": " + board.Offer[i].Name + ". " + board.Offer[i].Text);
            }
        }

        public static void Show(Observation now)
        {
            BoardView board = now.Board;
            Console.WriteLine("Duty " + board.Duty + ", scored " + board.Total + ". Pull " +
                Math.Min(board.Results.Count + 1, board.PullsAllowed) + " of " + board.PullsAllowed + ", " + board.ReflipsLeft + " re-flips left.");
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
                Console.WriteLine("  Evidence: " + string.Join(", ", now.Flaps.Evidence.Select((flap, i) => i + ": " + flap)));
            }
        }

        /// <summary>Null for events of other areas.</summary>
        public static string? Describe(GameEvent gameEvent) => gameEvent switch
        {
            BoardOpened opened => "The Board opens. The Duty is " + opened.Duty + ".",
            EvidencePinned pinned => pinned.Flap + " is pinned to cell " + pinned.Cell + ".",
            EvidenceUnpinned unpinned => "Cell " + unpinned.Cell + " is free again.",
            FlapsFlipped flipped => flipped.Cells.Count + " flaps turn over.",
            LockChanged changed => "Cell " + changed.Cell + (changed.Locked ? " is locked." : " is unlocked."),
            PullScored scored => string.Join("\n  ", scored.Result.Sheet.Steps.Select(Describe)) +
                "\n  Pull " + scored.Pull + " scores " + scored.Result.Sheet.Total + ". Together " + scored.Total + " of " + scored.Duty + ".",
            BoardClosed closed => closed.DutyMet ? "The Duty is met." : "The Duty is missed.",
            SealTaken taken => "You take " + taken.SealId + ".",
            EvidenceFiled filed => filed.Flap + " joins the pool.",
            EvidenceArchived archived => archived.Count + " unused Evidence flaps go to the archive.",
            _ => null,
        };

        private static string Describe(ScoreStep step)
        {
            string what = step.Kind switch
            {
                ScoreStepKind.Pattern => step.Pattern + " on cells " + string.Join(" ", step.Cells),
                ScoreStepKind.Flap => "  flap on cell " + step.Cells[0],
                ScoreStepKind.HighestFlap => "No pattern, so the highest flap counts",
                ScoreStepKind.Seal => step.SealId!,
                ScoreStepKind.Multiplier => step.SealId!,
                _ => throw new InvalidOperationException("Nothing shows " + step.Kind + "."),
            };
            if (step.Kind == ScoreStepKind.Multiplier)
            {
                string factor = (step.Multiplier / 1000m).ToString(CultureInfo.InvariantCulture);
                return (what + ": x" + factor).PadRight(64) + step.TotalAfter;
            }

            string added = (step.Proof > 0 ? ", +" + step.Proof + " Proof" : "") + (step.Weight > 0 ? ", +" + step.Weight + " Weight" : "");
            return (what + added).PadRight(64) + step.ProofAfter + " x " + step.WeightAfter + " = " + step.TotalAfter;
        }

        private static string Draw(int cell, CellView view) =>
            cell + ":" + (view.Flap is { } flap ? flap.ToString() : "-") + (view.IsPinned ? " pin" : view.IsLocked ? " lock" : "");

        private static bool TryNumber(string text, out int number) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }
}
