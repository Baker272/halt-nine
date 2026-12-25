#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core.Board;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>The Board: Evidence to pin, the lever, flips, the score and its maths.</summary>
    internal static class BoardPhase
    {
        private static readonly Suit[] Suits = { Suit.Paper, Suit.Goods, Suit.Body, Suit.Word, Suit.Coin };

        public static PhaseContent Build(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            var content = new PhaseContent { Docked = PatternPage(desk) };
            content.Pages.Add(new Page(Pages.Evidence, desk.Words.Game.NameOf(GameWord.Evidence), () => Evidence(desk)));
            if (board.Preview != null || board.Results.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Maths, desk.Words.Ui("page.maths"), () => Maths(desk)));
            }

            if (board.Rack.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Seals, desk.Words.Game.NameOf(GameWord.Rack), () => Rack(desk)));
            }

            AddControls(desk, content);
            return content;
        }

        public static Page PatternPage(IDesk desk) => new Page(Pages.Patterns, desk.Words.Ui("page.patterns"), () => Patterns(desk));

        public static VisualElement SealCard(SealDefinition seal, Action? tapped)
        {
            VisualElement card = tapped == null ? Make.Box("seal") : Make.Tap(tapped, "seal", "seal-offer");
            return card.Holding(Make.Box("seal-head").Holding(Make.Text(seal.Name, "seal-name"), Make.Text(seal.Text, "seal-text")));
        }

        public static VisualElement FlapTile(Flap flap)
        {
            VisualElement tile = Make.Box("flap", "suit-" + flap.Suit.ToString().ToLowerInvariant()).Holding(Make.Sign(Signs.Of(flap.Suit), "flap-sign"));
            if (flap.Suit != Suit.Soot)
            {
                tile.Add(Make.Text(flap.Value.ToString(System.Globalization.CultureInfo.InvariantCulture), "flap-value"));
            }

            return tile;
        }

        /// <summary>Tapping a cell pins, unpins, keeps or lets go, whatever fits right now.</summary>
        public static void TapCell(IDesk desk, int cell)
        {
            BoardView board = desk.Now.Board;
            CellView view = board.Cells[cell];
            switch (board.Stage)
            {
                case BoardStage.Flipping when !view.IsPinned:
                    desk.Do(new SetLock(cell, !view.IsLocked));
                    break;
                case BoardStage.Pinning when view.IsPinned:
                    desk.Do(new Unpin(cell));
                    break;
                case BoardStage.Pinning when desk.View.Evidence is { } evidence:
                    desk.Do(new Pin(evidence, cell, desk.View.Suit));
                    break;
            }
        }

        public static VisualElement Maths(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            VisualElement all = Make.Box();
            if (board.Preview != null)
            {
                all.Add(Sheet(desk, desk.Words.Ui("right_now", ("score", board.Preview.Total)), board.Preview));
            }

            for (int i = board.Results.Count - 1; i >= 0; i--)
            {
                all.Add(Sheet(desk, desk.Words.Ui("pull.scored", ("number", i + 1), ("score", board.Results[i].Sheet.Total)), board.Results[i].Sheet));
            }

            return all;
        }

        private static VisualElement Sheet(IDesk desk, string title, ScoreSheet sheet)
        {
            VisualElement result = Make.Box("sheet").Holding(Make.Text(title, "sheet-title"));
            foreach (ScoreStep step in sheet.Steps)
            {
                result.Add(Make.Box("step").When(step.Kind == ScoreStepKind.Flap, "step-flap").Holding(
                    Make.Text(desk.Words.Game.Describe(step).ToString(), "step-name"), Make.Text(desk.Words.Game.Maths(step), "step-total")));
            }

            return result;
        }

        private static VisualElement Evidence(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            IReadOnlyList<Flap> evidence = desk.Now.Flaps.Evidence;
            bool canPin = board.Stage == BoardStage.Pinning;
            string hint = board.Stage switch
            {
                BoardStage.Pinning => evidence.Count == 0 ? desk.Words.Ui("pins.none") : desk.Words.Ui("pins.some", ("number", board.PinsAllowed)),
                BoardStage.Flipping => desk.Words.Ui("flipping"),
                _ => desk.Words.Ui("closed"),
            };
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Game.NameOf(GameWord.Evidence), "sheet-title", "tab-title"), Make.Text(hint, "body"));
            if (canPin && evidence.Count > 0)
            {
                sheet.Add(Pins(desk));
            }

            VisualElement tray = Make.Box("row", "tray");
            for (int i = 0; i < evidence.Count; i++)
            {
                int index = i;
                bool isPinned = board.Cells.Any(c => c.EvidenceIndex == index);
                VisualElement tile = Make.Tap(
                    () => desk.Change(view =>
                    {
                        view.Evidence = view.Evidence == index ? (int?)null : index;
                        view.Suit = evidence[index].Suit;
                    }),
                    "evidence").When(isPinned, "spent").When(desk.View.Evidence == index, "armed");
                tray.Add(tile.Holding(FlapTile(evidence[i])));
            }

            sheet.Add(tray);
            if (canPin && desk.View.Evidence is { } chosen && chosen < evidence.Count)
            {
                sheet.Add(Make.Text(desk.Words.Ui("file_as"), "chapter"));
                VisualElement suits = Make.Box("row");
                foreach (Suit suit in Suits)
                {
                    bool isTrue = suit == evidence[chosen].Suit;
                    suits.Add(Make.Tap(() => desk.Change(view => view.Suit = suit), "suit").When(desk.View.Suit == suit, "armed").Holding(
                        Make.Sign(Signs.Of(suit), "suit-sign"),
                        Make.Text(desk.Words.Game.NameOf(suit), "tool-text"),
                        Make.Text(isTrue ? desk.Words.Ui("true_suit", ("bonus", desk.Rules.Board.TrueSuitBonus)) : "", "suit-bonus")).Explained(desk, () => desk.Words.Game.About(suit)));
                }

                sheet.Add(suits);
            }

            return sheet;
        }

        /// <summary>One place for each pin of this pull. Those that an Exhibit opened hang on a tag.</summary>
        private static VisualElement Pins(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            int used = board.Cells.Count(cell => cell.IsPinned);
            VisualElement pins = Make.Box("pins");
            for (int i = 0; i < board.PinsAllowed; i++)
            {
                VisualElement place = Make.Box("pin-place").When(i < used, "pin-used");
                pins.Add(i < desk.Rules.Board.PinsPerPull ? place : Tag().Holding(place));
            }

            pins.Add(Make.Text(desk.Words.Ui("pins.used", ("number", used), ("all", board.PinsAllowed)), "small", "pins-text"));
            return board.PinsAllowed > desk.Rules.Board.PinsPerPull
                ? pins.Explained(desk, () => desk.Words.Game.About(GameWord.Exhibit))
                : pins;
        }

        /// <summary>The paper tag of an Exhibit, the same as the ones that hang on the Board.</summary>
        public static VisualElement Tag() => Make.Box("exhibit-tag");

        private static VisualElement Rack(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Game.NameOf(GameWord.Rack), "sheet-title", "tab-title"));
            foreach (SealDefinition seal in desk.Now.Board.Rack)
            {
                sheet.Add(SealCard(seal, null));
            }

            return sheet;
        }

        private static VisualElement Patterns(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet", "book").Holding(
                Make.Text(desk.Words.Ui("page.patterns"), "sheet-title", "tab-title"), Make.Text(desk.Words.Game.About(GameWord.Score), "body"));
            foreach (PatternKind kind in (PatternKind[])Enum.GetValues(typeof(PatternKind)))
            {
                sheet.Add(Make.Box("pattern").Holding(
                    Make.Box("grow").Holding(Make.Text(desk.Words.Game.NameOf(kind), "field-value"), Make.Text(desk.Words.Game.About(kind), "body"))));
            }

            return sheet;
        }

        private static void AddControls(IDesk desk, PhaseContent content)
        {
            VisualElement controls = content.Controls;
            BoardView board = desk.Now.Board;
            switch (board.Stage)
            {
                case BoardStage.Pinning:
                    controls.Add(Make.Button(desk.Words.Ui("pull", ("number", board.Results.Count + 1), ("all", board.PullsAllowed)), () => desk.Do(new PullLever()), "main"));
                    break;
                case BoardStage.Flipping:
                    if (board.ReflipsLeft == 0)
                    {
                        content.Strip = Make.Box("thread");
                        if (board.ReflipPrice > board.Pressure)
                        {
                            content.Strip.Add(Make.Text(desk.Words.Ui("reflip.none", ("price", board.ReflipPrice), ("pressure", board.Pressure)), "hint"));
                        }

                        if (board.Results.Count == board.PullsAllowed - 1)
                        {
                            content.Strip.Add(Make.Text(desk.Words.Ui("needed", ("number", board.Duty - board.Total.Value)), "hint"));
                        }
                    }

                    VisualElement row = Make.Box("row");
                    if (board.ReflipsLeft > 0)
                    {
                        string text = board.FreeReflipsLeft > 0
                            ? desk.Words.Ui("reflip.free", ("number", board.FreeReflipsLeft))
                            : desk.Words.Ui("reflip.paid", ("price", board.ReflipPrice));
                        row.Add(Make.Button(text, () => desk.Do(new Reflip()), "main", "grow").Explained(desk, () => desk.Words.Game.About(GameWord.Reflip)));
                    }

                    row.Add(Make.Button(
                        desk.Words.Ui("score"), () => desk.Do(new ScoreBoard()), board.ReflipsLeft > 0 ? "quiet" : "main", "grow"));
                    controls.Add(row);
                    break;
                case BoardStage.Closed:
                    if (desk.View.Evidence is { } evidence)
                    {
                        controls.Add(Make.Button(desk.Words.Ui("into_pool"), () => desk.Do(new FileIntoPool(evidence)), "main"));
                    }

                    controls.Add(Make.Button(desk.Words.Ui("leave_board"), () => desk.Do(new LeaveBoard()), desk.View.Evidence == null ? "main" : "quiet"));
                    break;
            }
        }
    }
}
