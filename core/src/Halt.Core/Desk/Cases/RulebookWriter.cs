#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Writes the rulebook for one day. Everything a case is judged by must be a line in it.</summary>
    internal static class RulebookWriter
    {
        /// <summary>One day in this many asks for a medical slip on top.</summary>
        private const int DaysPerSlipCheck = 3;

        private const int PapersToBackAStory = 1;

        /// <summary>Hiding places have to be empty.</summary>
        private const int DarkestHidingPlace = 0;

        private static readonly Verdict[] MildestFirst = { Verdict.Refuse, Verdict.Detain };

        private static readonly DocumentKind[] UsualPapers = { DocumentKind.Passport, DocumentKind.TransitCard, DocumentKind.FreightWaybill };

        /// <param name="isFirstDay">See <see cref="FirstDay"/>.</param>
        public static IReadOnlyList<Fact> Write(int day, Rolls rolls, GameRules rules, bool isFirstDay = false)
        {
            var lines = new List<Fact>();
            Add(FactField.Today, FactValue.Of(FactKind.Date, Calendar.DateOfDay(day)));
            Add(FactField.DaysPerMonth, FactValue.Of(FactKind.Days, Calendar.DaysPerMonth));
            Add(FactField.MonthsPerYear, FactValue.Of(FactKind.Number, Calendar.MonthsPerYear));
            foreach (DocumentKind kind in isFirstDay ? FirstDay.RequiredPapers : UsualPapers)
            {
                Add(FactField.RequiredDocument, FactValue.Of(FactKind.Document, (int)kind));
            }

            if (!isFirstDay && rolls.For(RollPurpose.Bulletin, day, 0).Range(0, DaysPerSlipCheck) == 0)
            {
                Add(FactField.RequiredDocument, FactValue.Of(FactKind.Document, (int)DocumentKind.MedicalSlip));
            }

            foreach (Region region in rules.World.Regions)
            {
                Add(FactField.SealShape, FactValue.Of(FactKind.SealShape, region.SealShape.Id), region.Term.Id);
                Add(FactField.ClosedOn, FactValue.Of(FactKind.Weekday, region.ClosedWeekday), region.Term.Id);
                Add(FactField.SerialMultiple, FactValue.Of(FactKind.Number, region.SerialMultiple), region.Term.Id);
                Add(FactField.GraceDays, FactValue.Of(FactKind.Days, region.GraceDays), region.Term.Id);
            }

            foreach (Place place in rules.World.Places)
            {
                if (place.IsOnLine)
                {
                    Add(FactField.Stop, FactValue.Of(FactKind.Place, place.Term.Id));
                    Add(FactField.Landmark, FactValue.Of(FactKind.Landmark, place.Landmark.Id), place.Term.Id);
                }
            }

            Add(FactField.FreeToChange, FactValue.Of(FactKind.Field, (int)FactField.Hat));
            Add(FactField.HeightAllowance, FactValue.Of(FactKind.Height, rules.Desk.Allowances.Height));
            Add(FactField.WeightAllowance, FactValue.Of(FactKind.Weight, rules.Desk.Allowances.Weight));
            Add(FactField.LeanAllowance, FactValue.Of(FactKind.Weight, rules.Desk.Allowances.Lean));
            Add(FactField.ShadowAllowance, FactValue.Of(FactKind.Number, DarkestHidingPlace));
            foreach (Verdict verdict in MildestFirst)
            {
                AddStamp(FactField.StampOrder, verdict);
            }

            AddStamp(FactField.StampForPapers, Verdict.Refuse);
            AddStamp(FactField.StampForStory, Verdict.Detain);
            Add(FactField.PapersToBackAStory, FactValue.Of(FactKind.Number, PapersToBackAStory));
            AddStamp(FactField.StampForIdentity, Verdict.Detain);
            AddStamp(FactField.StampForHiding, Verdict.Refuse);
            AddStamp(FactField.StampForClassA, Verdict.Detain);
            AddStamp(FactField.StampForClassB, Verdict.Refuse);
            foreach (GoodsDefinition goods in rules.World.Goods)
            {
                if (goods.Contraband == ContrabandClass.A || goods.Contraband == ContrabandClass.B)
                {
                    FactField field = goods.Contraband == ContrabandClass.A ? FactField.ForbiddenClassA : FactField.ForbiddenClassB;
                    Add(field, FactValue.Of(FactKind.Goods, goods.Term.Id));
                }
            }

            return lines;

            void AddStamp(FactField field, Verdict verdict) => Add(field, FactValue.Of(FactKind.Verdict, (int)verdict));

            void Add(FactField field, FactValue value, string subject = "") =>
                lines.Add(new Fact(new FactRef(FactSource.Rulebook, lines.Count, field), value, subject));
        }
    }
}
