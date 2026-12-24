#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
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
            content.Pages.Add(new Page(Pages.Evidence, desk.Words.Evidence, () => Evidence(desk)));
            if (board.Preview != null || board.Results.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Maths, desk.Words.Maths, () => Maths(desk)));
            }

            if (board.Rack.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Seals, desk.Words.Seals, () => Rack(desk)));
            }

            AddControls(desk, content.Controls);
            return content;
        }

        public static Page PatternPage(IDesk desk) => new Page(Pages.Patterns, desk.Words.Patterns, () => Patterns(desk));

        public static VisualElement SealCard(SealDefinition seal, Action? tapped)
        {
            VisualElement card = tapped == null ? Make.Box("seal") : Make.Tap(tapped, "seal", "seal-offer");
            return card.Holding(Make.Text(seal.Name, "seal-name"), Make.Text(seal.Text, "body"));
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
                all.Add(Sheet(desk, desk.Words.RightNow(board.Preview.Total), board.Preview));
            }

            for (int i = board.Results.Count - 1; i >= 0; i--)
            {
                all.Add(Sheet(desk, desk.Words.PullTitle(i + 1, board.Results[i].Sheet.Total), board.Results[i].Sheet));
            }

            return all;
        }

        private static VisualElement Sheet(IDesk desk, string title, ScoreSheet sheet)
        {
            VisualElement result = Make.Box("sheet").Holding(Make.Text(title, "sheet-title"));
            foreach (ScoreStep step in sheet.Steps)
            {
                result.Add(Make.Box("step").When(step.Kind == ScoreStepKind.Flap, "step-flap").Holding(
                    Make.Text(desk.Words.StepName(step, id => desk.Rules.Seals.First(s => s.Id == id).Name), "step-name"),
                    Make.Text(desk.Words.StepAdds(step), "step-adds"),
                    Make.Text(desk.Words.StepTotal(step), "step-total")));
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
                BoardStage.Pinning => desk.Words.PinHint(board.PinsAllowed, evidence.Count),
                BoardStage.Flipping => desk.Words.FlipHint,
                _ => desk.Words.Closed(board.DutyMet),
            };
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Evidence, "sheet-title"), Make.Text(hint, "body"));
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
                sheet.Add(Make.Text(desk.Words.FileAs, "chapter"));
                VisualElement suits = Make.Box("row");
                foreach (Suit suit in Suits)
                {
                    bool isTrue = suit == evidence[chosen].Suit;
                    suits.Add(Make.Tap(() => desk.Change(view => view.Suit = suit), "suit").When(desk.View.Suit == suit, "armed").Holding(
                        Make.Sign(Signs.Of(suit), "suit-sign"),
                        Make.Text(desk.Words.SuitName(suit), "tool-text"),
                        Make.Text(isTrue ? desk.Words.TrueSuit(desk.Rules.Board.TrueSuitBonus) : "", "suit-bonus")));
                }

                sheet.Add(suits);
            }

            return sheet;
        }

        private static VisualElement Rack(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet").Holding(Make.Text(desk.Words.Seals, "sheet-title"));
            foreach (SealDefinition seal in desk.Now.Board.Rack)
            {
                sheet.Add(SealCard(seal, null));
            }

            return sheet;
        }

        private static VisualElement Patterns(IDesk desk)
        {
            VisualElement sheet = Make.Box("sheet", "book").Holding(
                Make.Text(desk.Words.Patterns, "sheet-title"), Make.Text(desk.Words.Scoring, "body"));
            foreach (PatternKind kind in (PatternKind[])Enum.GetValues(typeof(PatternKind)))
            {
                sheet.Add(Make.Box("pattern").Holding(
                    Make.Box("grow").Holding(Make.Text(desk.Words.PatternName(kind), "field-value"), Make.Text(desk.Words.PatternShape(kind), "small")),
                    Make.Text(desk.Words.PatternWorth(desk.Rules.Board.ValueOf(kind)), "small", "pattern-worth")));
            }

            return sheet;
        }

        private static void AddControls(IDesk desk, VisualElement controls)
        {
            BoardView board = desk.Now.Board;
            switch (board.Stage)
            {
                case BoardStage.Pinning:
                    controls.Add(Make.Button(desk.Words.Pull(board.Results.Count + 1, board.PullsAllowed), () => desk.Do(new PullLever()), "main"));
                    break;
                case BoardStage.Flipping:
                    VisualElement row = Make.Box("row");
                    if (board.ReflipsLeft > 0)
                    {
                        row.Add(Make.Button(desk.Words.Flip(board.ReflipsLeft), () => desk.Do(new Reflip()), "main", "grow"));
                    }

                    row.Add(Make.Button(
                        desk.Words.TakeScore(board.Preview!.Total), () => desk.Do(new ScoreBoard()), board.ReflipsLeft > 0 ? "quiet" : "main", "grow"));
                    controls.Add(row);
                    break;
                case BoardStage.Closed:
                    if (desk.View.Evidence is { } evidence)
                    {
                        controls.Add(Make.Button(desk.Words.FileIt, () => desk.Do(new FileIntoPool(evidence)), "main"));
                    }

                    controls.Add(Make.Button(desk.Words.LeaveBoard, () => desk.Do(new LeaveBoard()), desk.View.Evidence == null ? "main" : "quiet"));
                    break;
            }
        }
    }
}
