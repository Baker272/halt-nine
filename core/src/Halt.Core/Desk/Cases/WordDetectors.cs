#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk.Facts;

namespace Halt.Core.Desk.Cases
{
    /// <summary>They say something that too few of their papers back.</summary>
    internal sealed class StoryMismatch : Detector
    {
        private readonly FactField _field;

        public StoryMismatch(TellKind kind, FactField field)
            : base(kind, Suit.Word)
        {
            _field = field;
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? said = at.Said(_field);
            List<Fact> papers = at.OnPapers(_field);
            if (said == null || papers.Count == 0)
            {
                return;
            }

            List<Fact> others = papers.FindAll(p => !p.Value.Equals(said.Value));
            if (papers.Count - others.Count < NumberOf(at.Line(FactField.PapersToBackAStory)))
            {
                found.Add(Report(at, FactField.StampForStory, said, others.ToArray()));
            }
        }
    }

    /// <summary>They name a sight that is not in the town they talk about.</summary>
    internal sealed class WrongLandmark : Detector
    {
        public WrongLandmark()
            : base(TellKind.WrongLandmark, Suit.Word)
        {
        }

        public override void Look(Inspection at, List<Tell> found)
        {
            Fact? said = at.Said(FactField.Landmark);
            Fact? town = at.Said(FactField.Destination);
            Fact? real = town == null ? null : at.Line(FactField.Landmark, town.Value.Text);
            if (said != null && real != null && !said.Value.Equals(real.Value))
            {
                found.Add(Report(at, FactField.StampForStory, said, real, town));
            }
        }
    }
}
