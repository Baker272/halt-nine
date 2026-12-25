#nullable enable
using Halt.Content;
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
            content.Pages.Add(new Page(Pages.Results, desk.Words.Ui("page.today"), () => Results(desk)));
            if (desk.Now.Board.Results.Count > 0)
            {
                content.Pages.Add(new Page(Pages.Maths, desk.Words.Ui("page.maths"), () => BoardPhase.Maths(desk)));
            }

            content.Controls.Add(desk.Now.Phase == Phase.RunOver
                ? Make.Button(desk.Words.Ui("new_run"), desk.StartAgain, "main")
                : Make.Button(desk.Words.Ui("next_day"), () => desk.Do(new EndDay()), "main"));
            return content;
        }

        public static VisualElement CaseCard(IDesk desk, CaseResult result, bool withReaction)
        {
            CaseSummary summary = desk.Words.Game.Summary(result);
            VisualElement card = Make.Box("sheet", "case").When(result.WasRight, "case-right").Holding(Make.Text(summary.Headline.ToString(), "case-title"));
            if (withReaction && result.Verdict is { } stamp)
            {
                card.Add(Make.Text(desk.Words.Ui("quote", ("line", desk.Words.Game.Reaction(desk.Now, result.PersonId, stamp))), "quote"));
            }

            foreach (CaseFinding finding in summary.Findings)
            {
                VisualElement text = Make.Box("grow").Holding(Make.Text(finding.Name, "tell-name"), Make.Text(finding.What.ToString(), "body"));
                if (finding.IsDecisive && !result.WasRight)
                {
                    text.Add(Make.Text(finding.Rule.ToString(), "small"));
                }

                card.Add(Make.Box("tell").When(finding.WasFound, "tell-found").Holding(Make.Text(finding.Label, "tell-mark"), text));
            }

            if (summary.Exhibit is { } exhibit)
            {
                card.Add(Make.Box("earned-line").Holding(BoardPhase.Tag(), Make.Text(exhibit.ToString(), "body", "grow", "exhibit-text")));
            }

            if (result.Flaps.Count > 0)
            {
                VisualElement earned = Make.Box("earned");
                for (int i = 0; i < result.Flaps.Count; i++)
                {
                    earned.Add(Make.Box("earned-line").Holding(
                        BoardPhase.FlapTile(result.Flaps[i]), Make.Text(summary.Earned[i].ToString(), "body", "grow")));
                }

                card.Add(earned);
            }

            return card;
        }

        private static VisualElement Results(IDesk desk)
        {
            VisualElement day = Make.Box("sheet").Holding(Make.Text(desk.Words.Game.NameOf(desk.Now.Phase), "sheet-title", "tab-title"));
            foreach (TextLine line in desk.Words.Game.DayEnd(desk.Now))
            {
                day.Add(Make.Text(line.ToString(), "body"));
            }

            VisualElement all = Make.Box().Holding(day);
            foreach (DayMoment moment in desk.Words.Game.WhatMattered(desk.Now))
            {
                all.Add(Moment(desk, moment));
            }

            foreach (CaseResult result in desk.Now.Desk.Results)
            {
                all.Add(CaseCard(desk, result, withReaction: false));
            }

            return all;
        }

        /// <summary>One thing that mattered today, with the flap or the tag it is about.</summary>
        private static VisualElement Moment(IDesk desk, DayMoment moment)
        {
            VisualElement text = Make.Box("grow");
            for (int i = 0; i < moment.Lines.Count; i++)
            {
                text.Add(Make.Text(moment.Lines[i].ToString(), i == 0 ? "tell-name" : "body"));
            }

            VisualElement card = Make.Box("sheet", "moment");
            if (moment.Kind == DayMomentKind.Exhibits)
            {
                card.Add(BoardPhase.Tag());
            }
            else if (desk.Now.DayEnd?.BestPull?.Carrier is { } carrier)
            {
                card.Add(BoardPhase.FlapTile(carrier.Flap));
            }

            return card.Holding(text);
        }
    }
}
