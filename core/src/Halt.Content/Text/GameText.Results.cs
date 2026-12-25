#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;

namespace Halt.Content
{
    // What happened to a case, and the start and the end of a day.
    public sealed partial class GameText
    {
        private const int Openings = 18;

        /// <summary>What to show after a stamp, or for somebody who left without one.</summary>
        public CaseSummary Summary(CaseResult result)
        {
            // The same trouble can show in several papers. One line for it is enough, a found one if there is one.
            CaseFinding[] findings = result.Tells
                .Where(tell => !IsCoveredByGoods(tell, result))
                .GroupBy(tell => (tell.Kind, tell.Fact.Ref.Field, tell.Fact.Value, tell.Fact.Subject))
                .Select(same => same.FirstOrDefault(tell => tell.WasFound) ?? same.First())
                .OrderBy(tell => tell.WasFound ? 0 : 1)
                .Select(tell => Describe(tell, result))
                .ToArray();
            TextLine? exhibit = _rules.Board.MostExhibitPins > 0 && Exhibit.IsEarnedBy(result) ? _table.Line("case.exhibit") : null;
            return new CaseSummary(Headline(result), result.Flaps.Select(flap => Earned(flap, result)).ToArray(), exhibit, findings);
        }

        /// <summary>What hangs on the wall at Dawn. The first line says what today's train is like, if there is something to say.</summary>
        public IReadOnlyList<TextLine> Bulletin(Observation now)
        {
            var lines = new List<TextLine>();
            if (now.Theme is { } theme)
            {
                lines.Add(_table.Line(theme.Id + ".today"));
            }

            lines.Add(_table.Line("bulletin.opening." + (((now.Day - 1) % Openings) + 1)));
            foreach (Fact line in now.Desk.Rulebook)
            {
                if (line.Ref.Field == FactField.Today)
                {
                    lines.Add(_table.Line("bulletin.today", Filled("date", line)));
                }
                else if (line.Ref.Field == FactField.RequiredDocument && line.Value.Number == (int)DocumentKind.MedicalSlip)
                {
                    lines.Add(_table.Line("bulletin.medical_slip", Filled("paper", line)));
                }
                else if (line.Ref.Field == FactField.RequiredDocument && line.Value.Number == (int)DocumentKind.FreightWaybill && now.Options.IsFirstRun && now.Day == 2)
                {
                    // The first day of a first run goes without it, so somebody has to say that it is new.
                    lines.Add(_table.Line("bulletin.waybill", Filled("paper", line)));
                }
            }

            if (now.Day == 1)
            {
                if (now.Options.IsFirstRun)
                {
                    lines.Add(_table.Line("bulletin.how_to_claim"));
                }

                lines.Add(_table.Line("bulletin.claims", new Slot("most", Cite.MostForOneCase)));
            }

            lines.Add(_table.Line("bulletin.duty", new Slot("duty", now.Board.Duty)));
            if (now.Board.Offer.Count > 0)
            {
                lines.Add(_table.Line("bulletin.offer"));
            }
            else if (now.Board.Rack.Count >= _rules.Board.RackSlots)
            {
                lines.Add(_table.Line("bulletin.full_rack", new Slot("number", _rules.Board.RackSlots)));
            }

            return lines;
        }

        /// <summary>The end of the day, above the list of its cases.</summary>
        public IReadOnlyList<TextLine> DayEnd(Observation now)
        {
            IReadOnlyList<CaseResult> results = now.Desk.Results;
            int right = results.Count(r => r.WasRight && r.Verdict != null);
            int leftAlone = results.Count(r => r.Verdict == null);
            var lines = new List<TextLine>
            {
                _table.Line(now.Board.DutyMet ? "day_end.duty.met" : "day_end.duty.missed"),
                _table.Line("day_end.score", new Slot("score", now.Board.Total.Value), new Slot("duty", now.Board.Duty)),
                _table.Line("day_end.stamps", new Slot("right", right), new Slot("all", results.Count)),
            };
            if (!now.Board.DutyMet)
            {
                // Behind the score, because it answers the question that the score asks.
                lines.Insert(2, _table.Line(now.Day >= RunLayout.Days ? "day_end.missed.last" : "day_end.missed.next"));
            }

            if (leftAlone > 0)
            {
                lines.Add(_table.Line(_table.FormFor("day_end.unchecked", leftAlone), new Slot("number", leftAlone)));
            }

            lines.Add(_table.Line("day_end.closing." + (right == results.Count ? "all" : right > 0 ? "some" : "none")));
            if (now.NextTheme is { } next)
            {
                // Last, because it is the reason to go on.
                lines.Add(_table.Line(next.Id + ".tomorrow"));
            }

            return lines;
        }

        /// <summary>Whoever claimed the goods also knew the hiding place they came from, so it is no second thing to point out.</summary>
        private static bool IsCoveredByGoods(Tell tell, CaseResult result) =>
            tell.Kind == TellKind.SomethingHidden && !tell.WasFound &&
            result.Tells.Any(goods => goods.Kind == TellKind.ForbiddenGoods && goods.WasFound && goods.Fact.Subject == tell.Fact.Subject);

        private TextLine Headline(CaseResult result)
        {
            var name = new Slot("name", result.Name);
            bool isClean = result.Tells.Count == 0;
            if (result.Verdict == null)
            {
                return _table.Line(isClean ? "case.unchecked.clean" : "case.unchecked.guilty", name);
            }

            Verdict stamp = result.Verdict.Value;
            if (stamp == Verdict.Seal)
            {
                return _table.Line("case.sealed", name);
            }

            bool letGo = stamp == Verdict.Pass || stamp == Verdict.Settle;
            if (IsUnproven(result))
            {
                return _table.Line("case.unproven." + TextTable.KeyOf(stamp), name);
            }

            if (result.WasRight && result.WasProofCancelled)
            {
                return _table.Line("case.cancelled." + TextTable.KeyOf(stamp), name);
            }

            string group = result.WasRight ? "case.right." : isClean ? "case.innocent." : "case.missed.";
            return !result.WasRight && !isClean && !letGo
                ? _table.Line("case.other_stamp", name, new Slot("stamp", NameOf(result.RightVerdict)))
                : _table.Line(group + TextTable.KeyOf(stamp), name);
        }

        /// <summary>The right stamp for somebody guilty, without a claim that shows why.</summary>
        private static bool IsUnproven(CaseResult result) =>
            result.WasRight && result.Verdict != null && result.Tells.Count > 0 && !result.Tells.Any(tell => tell.WasFound);

        private TextLine Earned(Flap flap, CaseResult result)
        {
            if (flap.Suit == Suit.Soot)
            {
                return _table.Line(result.WasProofCancelled ? "case.earned.soot.cancelled" : "case.earned.soot");
            }

            // Somebody who never claims loses a lot over a day, so this is the place to say it.
            string key = IsUnproven(result) ? "case.earned.flap.unproven" : result.WasRight && result.WasProofCancelled ? "case.earned.flap.cancelled" : "case.earned.flap";
            return _table.Line(key, new Slot("suit", NameOf(flap.Suit)), new Slot("number", flap.Value));
        }

        private CaseFinding Describe(Tell tell, CaseResult result) => new CaseFinding(
            tell.Kind,
            tell.WasFound,
            _table.Text(tell.WasFound ? "case.found" : "case.not_claimed"),
            NameOf(tell.Kind),
            WhatWasWrong(tell, result.Documents),
            Rule(tell.Rule),
            tell.Demands == result.RightVerdict);

        private TextLine WhatWasWrong(Tell tell, IReadOnlyList<DocumentKind> papers)
        {
            string key = "tell." + TextTable.KeyOf(tell.Kind);
            switch (tell.Kind)
            {
                case TellKind.PhotoMismatch:
                case TellKind.NotOnThisLine:
                case TellKind.PapersDisagree:
                case TellKind.LeanMismatch:
                    key += "." + TextTable.KeyOf(tell.Fact.Ref.Field);
                    break;
                case TellKind.ForbiddenGoods:
                    key += tell.Against[0].Ref.Field == FactField.ForbiddenClassA ? ".a" : ".b";
                    break;
            }

            var slots = new List<Slot> { Filled("fact", tell.Fact) };
            if (tell.Kind == TellKind.SomethingHidden)
            {
                slots.Add(SpaceOf(tell.Fact));
            }

            if (tell.Fact.Ref.Source == FactSource.Document)
            {
                slots.Add(PaperOf("paper", tell.Fact, papers));
            }

            if (tell.Against.Count > 0)
            {
                Fact against = tell.Against[0];
                slots.Add(Filled("against", against));
                if (against.Ref.Source == FactSource.Document)
                {
                    slots.Add(PaperOf("other_paper", against, papers));
                }
            }

            foreach (Fact other in tell.Against.Skip(1))
            {
                if (other.Ref.Field == FactField.Region)
                {
                    slots.Add(Filled("region", other));
                }
                else if (other.Ref.Field == FactField.Destination)
                {
                    slots.Add(Filled("town", other));
                }
            }

            return _table.Line(key, slots.ToArray());
        }

        /// <summary>The name of a paper as it stands inside a sentence, without a capital.</summary>
        private Slot PaperOf(string place, Fact detail, IReadOnlyList<DocumentKind> papers) =>
            new Slot(place, _table.Text("paper." + TextTable.KeyOf(papers[detail.Ref.Index])));
    }
}
