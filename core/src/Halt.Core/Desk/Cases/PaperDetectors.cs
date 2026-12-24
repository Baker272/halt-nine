#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>A paper is good up to and including the date on it, and passports for the grace days of their region.</summary>
    internal sealed class ExpiredPaper : Detector
    {
        public ExpiredPaper()
            : base(TellKind.Expired, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? today = at.Line(FactField.Today);
            foreach (Fact expires in at.OnPapers(FactField.Expires))
            {
                Fact? region = at.Papers[expires.Ref.Index] == DocumentKind.Passport ? at.OnPaper(DocumentKind.Passport, FactField.Region) : null;
                Fact? grace = region == null ? null : at.Line(FactField.GraceDays, region.Value.Text);
                if (today != null && today.Value.Number > expires.Value.Number + NumberOf(grace))
                {
                    found.Add(Report(at, FactField.StampForPapers, expires, today, grace));
                }
            }
        }
    }

    internal sealed class IssuedOnClosedDay : Detector
    {
        public IssuedOnClosedDay()
            : base(TellKind.IssuedOnClosedDay, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? issued = at.OnPaper(DocumentKind.Passport, FactField.Issued);
            Fact? region = at.OnPaper(DocumentKind.Passport, FactField.Region);
            Fact? closed = region == null ? null : at.Line(FactField.ClosedOn, region.Value.Text);
            if (issued != null && closed != null && Calendar.WeekdayOf(issued.Value.Number) == closed.Value.Number)
            {
                found.Add(Report(at, FactField.StampForPapers, issued, closed, region));
            }
        }
    }

    internal sealed class WrongSealShape : Detector
    {
        public WrongSealShape()
            : base(TellKind.WrongSealShape, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? shape = at.OnPaper(DocumentKind.Passport, FactField.SealShape);
            Fact? region = at.OnPaper(DocumentKind.Passport, FactField.Region);
            Fact? real = region == null ? null : at.Line(FactField.SealShape, region.Value.Text);
            if (shape != null && real != null && !shape.Value.Equals(real.Value))
            {
                found.Add(Report(at, FactField.StampForPapers, shape, real, region));
            }
        }
    }

    /// <summary>The passport belongs to somebody else. Hats do not count, because people change them.</summary>
    internal sealed class WrongPhoto : Detector
    {
        private readonly FactField _field;

        public WrongPhoto(FactField field)
            : base(TellKind.PhotoMismatch, Suit.Paper)
        {
            _field = field;
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? photo = at.OnPaper(DocumentKind.Passport, _field);
            Fact? face = FactList.Find(at.Facts, new FactRef(FactSource.Face, 0, _field));
            if (photo == null || face == null || photo.Value.Equals(face.Value))
            {
                return;
            }

            Fact? allowance = _field == FactField.Height ? at.Line(FactField.HeightAllowance) : null;
            int difference = System.Math.Abs(photo.Value.Number - face.Value.Number);
            if (allowance == null || difference > allowance.Value.Number)
            {
                found.Add(Report(at, FactField.StampForIdentity, photo, face, allowance));
            }
        }
    }

    internal sealed class BadSerial : Detector
    {
        public BadSerial()
            : base(TellKind.BadSerial, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? serial = at.OnPaper(DocumentKind.Passport, FactField.Serial);
            Fact? region = at.OnPaper(DocumentKind.Passport, FactField.Region);
            Fact? rule = region == null ? null : at.Line(FactField.SerialMultiple, region.Value.Text);
            if (serial != null && rule != null && !SerialNumber.IsReal(serial.Value.Number, rule.Value.Number))
            {
                found.Add(Report(at, FactField.StampForPapers, serial, rule, region));
            }
        }
    }

    /// <summary>
    /// Trains here do not go where they want to go, or where they say they come from. Every paper and
    /// word that names the place counts.
    /// </summary>
    internal sealed class NotOnThisLine : Detector
    {
        public NotOnThisLine()
            : base(TellKind.NotOnThisLine, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            foreach (FactField field in new[] { FactField.Destination, FactField.BoardedAt })
            {
                List<Fact> named = at.OnPapers(field);
                Fact? said = at.Said(field);
                if (said != null)
                {
                    named.Add(said);
                }

                foreach (Fact town in named)
                {
                    if (at.LineWith(FactField.Stop, town.Value) == null)
                    {
                        found.Add(ReportAlone(at, FactField.StampForPapers, town));
                    }
                }
            }
        }
    }

    /// <summary>Another paper spells the name differently from the passport.</summary>
    internal sealed class NameSpelledTwoWays : Detector
    {
        public NameSpelledTwoWays()
            : base(TellKind.NameSpelledTwoWays, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? real = at.OnPaper(DocumentKind.Passport, FactField.Name);
            List<Fact> names = at.OnPapers(FactField.Name);
            foreach (Fact name in names)
            {
                if (real != null && !name.Value.Equals(real.Value))
                {
                    found.Add(Report(at, FactField.StampForPapers, name, names.FindAll(n => !n.Value.Equals(name.Value)).ToArray()));
                }
            }
        }
    }

    /// <summary>The rulebook line is the proof. There is nothing else to point at.</summary>
    internal sealed class MissingDocument : Detector
    {
        public MissingDocument()
            : base(TellKind.MissingDocument, Suit.Paper)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            foreach (Fact line in at.Rulebook)
            {
                if (line.Ref.Field == FactField.RequiredDocument && !Has(at.Papers, (DocumentKind)line.Value.Number))
                {
                    found.Add(ReportAlone(at, FactField.StampForPapers, line));
                }
            }
        }

        private static bool Has(IReadOnlyList<DocumentKind> papers, DocumentKind kind)
        {
            foreach (DocumentKind paper in papers)
            {
                if (paper == kind)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Two papers that cannot both be true. The one that their owner contradicts is the wrong one.</summary>
    internal sealed class PapersDisagree : Detector
    {
        private readonly FactField _field;

        public PapersDisagree(FactField field)
            : base(TellKind.PapersDisagree, Suit.Paper)
        {
            _field = field;
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            List<Fact> papers = at.OnPapers(_field);
            Fact? said = at.Said(_field);
            Fact? wrong = papers.Find(p => said != null && !p.Value.Equals(said.Value)) ?? papers.Find(p => !p.Value.Equals(papers[0].Value));
            if (wrong == null || papers.TrueForAll(p => p.Value.Equals(wrong.Value)))
            {
                return;
            }

            var others = new List<Fact?>(papers.FindAll(p => !p.Value.Equals(wrong.Value)));
            if (said != null && !said.Value.Equals(wrong.Value))
            {
                others.Add(said);
            }

            found.Add(Report(at, FactField.StampForPapers, wrong, others.ToArray()));
        }
    }
}
