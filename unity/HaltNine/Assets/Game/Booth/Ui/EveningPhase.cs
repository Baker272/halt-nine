#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>The end of the day, and the card that says how a case really was.</summary>
    internal static class EveningPhase
    {
        public static PhaseContent Build(IDesk desk)
        {
            var content = new PhaseContent { Docked = BoardPhase.PatternPage(desk) };
            content.Pages.Add(new Page(Pages.Results, desk.Words.Results, () => Results(desk)));
            if (desk.Now.Board.Results.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Maths, desk.Words.Maths, () => BoardPhase.Maths(desk)));
            }

            content.Controls.Add(desk.Now.Phase == Phase.RunOver
                ? Make.Button(desk.Words.NewRun, desk.StartAgain, "main")
                : Make.Button(desk.Words.NextDay, () => desk.Do(new EndDay()), "main"));
            return content;
        }

        public static VisualElement CaseCard(IDesk desk, CaseResult result)
        {
            Words words = desk.Words;
            VisualElement card = Make.Box("sheet", "case").When(result.WasRight, "case-right").Holding(
                Make.Text(words.Verdicts(result), "case-title"),
                Make.Text(words.Because(result), "body"));

            // One fault can show in several places. Say it once, with the place the player found if there is one.
            foreach (IGrouping<TellKind, Tell> group in result.Tells.GroupBy(t => t.Kind))
            {
                Tell tell = group.FirstOrDefault(t => t.WasFound) ?? group.First();
                card.Add(Make.Box("tell").When(tell.WasFound, "tell-found").Holding(
                    Make.Text(tell.WasFound ? words.Found : words.Missed, "tell-mark"),
                    Make.Box("grow").Holding(Make.Text(words.TellName(tell.Kind), "body"), Make.Text(words.TellPlaces(tell), "small"))));
            }

            string rule = words.RuleBehind(result);
            if (rule.Length > 0)
            {
                card.Add(Make.Text(rule, "small"));
            }

            if (result.Flaps.Count > 0)
            {
                VisualElement earned = Make.Box("row", "earned").Holding(Make.Text(words.Earned, "small"));
                foreach (Flap flap in result.Flaps)
                {
                    earned.Add(BoardPhase.FlapTile(flap));
                }

                card.Add(earned);
            }

            return card;
        }

        private static VisualElement Results(IDesk desk)
        {
            BoardView board = desk.Now.Board;
            string title = desk.Now.Phase == Phase.RunOver ? desk.Words.RunOver : desk.Words.DayDone(desk.Now.Day);
            VisualElement all = Make.Box().Holding(
                Make.Box("sheet").Holding(Make.Text(title, "sheet-title"), Make.Text(desk.Words.DutyResult(board.Total.Value, board.Duty), "body")));
            foreach (CaseResult result in desk.Now.Desk.Results)
            {
                all.Add(CaseCard(desk, result));
            }

            return all;
        }
    }
}
