#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    internal sealed class WeightMismatch : Detector
    {
        public WeightMismatch()
            : base(TellKind.WeightMismatch, Suit.Goods)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? shown = FactList.Find(at.Facts, CaseFacts.ScaleWeight);
            Fact? declared = at.OnPaper(DocumentKind.FreightWaybill, FactField.Weight);
            Fact? allowance = at.Line(FactField.WeightAllowance);
            if (shown != null && declared != null && Math.Abs(shown.Value.Number - declared.Value.Number) > NumberOf(allowance))
            {
                found.Add(Report(at, FactField.StampForHiding, shown, declared, allowance));
            }
        }
    }

    /// <summary>The bag pulls the scale in a way that the things lying open in it do not explain.</summary>
    internal sealed class LeanMismatch : Detector
    {
        private readonly FactField _field;

        public LeanMismatch(FactField field)
            : base(TellKind.LeanMismatch, Suit.Goods)
        {
            _field = field;
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? shown = FactList.Find(at.Facts, CaseFacts.Shown(_field));
            Fact? expected = FactList.Find(at.Facts, CaseFacts.Expected(_field));
            Fact? allowance = at.Line(FactField.LeanAllowance);
            if (shown != null && expected != null && Math.Abs(shown.Value.Number - expected.Value.Number) > NumberOf(allowance))
            {
                found.Add(Report(at, FactField.StampForHiding, shown, expected, allowance));
            }
        }
    }

    /// <summary>Hiding places have to be as empty as the rulebook says, whatever lies in them.</summary>
    internal sealed class SomethingHidden : Detector
    {
        public SomethingHidden()
            : base(TellKind.SomethingHidden, Suit.Goods)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? allowance = at.Line(FactField.ShadowAllowance);
            foreach (Fact shadow in at.From(FactSource.Plate, FactField.Shadow))
            {
                if (shadow.Value.Number > NumberOf(allowance))
                {
                    found.Add(ReportAlone(at, FactField.StampForHiding, shadow, allowance));
                }
            }
        }
    }

    internal sealed class ForbiddenGoods : Detector
    {
        public ForbiddenGoods()
            : base(TellKind.ForbiddenGoods, Suit.Goods)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            foreach (Fact goods in at.From(FactSource.Bag, FactField.Goods))
            {
                if (at.LineWith(FactField.ForbiddenClassA, goods.Value) is { } strict)
                {
                    found.Add(ReportAlone(at, FactField.StampForClassA, goods, strict));
                }
                else if (at.LineWith(FactField.ForbiddenClassB, goods.Value) is { } line)
                {
                    found.Add(ReportAlone(at, FactField.StampForClassB, goods, line));
                }
            }
        }
    }
}
