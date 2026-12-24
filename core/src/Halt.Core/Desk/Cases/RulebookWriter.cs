#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>Writes the rulebook for one day. Everything a case is judged by must be a line in it.</summary>
    internal static class RulebookWriter
    {
        public static IReadOnlyList<Fact> Write(int day, GameRules rules)
        {
            var lines = new List<Fact>();
            Add(FactField.Today, FactValue.Of(FactKind.Date, Calendar.DateOfDay(day)));
            foreach (DocumentKind kind in new[] { DocumentKind.Passport, DocumentKind.FreightWaybill })
            {
                Add(FactField.RequiredDocument, FactValue.Of(FactKind.Document, (int)kind));
            }

            foreach (Region region in rules.World.Regions)
            {
                Add(FactField.SealShape, FactValue.Of(FactKind.SealShape, region.SealShape.Id), region.Term.Id);
                Add(FactField.ClosedOn, FactValue.Of(FactKind.Weekday, region.ClosedWeekday), region.Term.Id);
                Add(FactField.SerialMultiple, FactValue.Of(FactKind.Number, region.SerialMultiple), region.Term.Id);
            }

            foreach (Place place in rules.World.Places)
            {
                if (place.IsOnLine)
                {
                    Add(FactField.Stop, FactValue.Of(FactKind.Place, place.Term.Id));
                    Add(FactField.Landmark, FactValue.Of(FactKind.Landmark, place.Landmark.Id), place.Term.Id);
                }
            }

            Add(FactField.WeightAllowance, FactValue.Of(FactKind.Weight, rules.Desk.WeightAllowance));
            foreach (GoodsDefinition goods in rules.World.Goods)
            {
                if (goods.Contraband == ContrabandClass.A || goods.Contraband == ContrabandClass.B)
                {
                    FactField field = goods.Contraband == ContrabandClass.A ? FactField.ForbiddenClassA : FactField.ForbiddenClassB;
                    Add(field, FactValue.Of(FactKind.Goods, goods.Term.Id));
                }
            }

            return lines;

            void Add(FactField field, FactValue value, string subject = "") =>
                lines.Add(new Fact(new FactRef(FactSource.Rulebook, lines.Count, field), value, subject));
        }
    }
}
