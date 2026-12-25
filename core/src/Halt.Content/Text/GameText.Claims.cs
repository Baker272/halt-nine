#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Content
{
    // What a claim says.
    public sealed partial class GameText
    {
        /// <summary>
        /// One sentence with what these facts claim about the passenger at the desk, before or after the
        /// player claims it. It says the same for a right and a wrong claim.
        /// </summary>
        public TextLine Claim(Observation now, FactRef first, FactRef? second)
        {
            PassengerView person = now.Desk.Passenger!;
            ClaimMeaning meaning = ClaimReader.MeaningOf(first, second);
            var facts = new List<Fact> { Known(first) };
            if (second != null)
            {
                facts.Add(Known(second.Value));
            }

            // The detail about the passenger comes first. Only a missing paper is a line of the rulebook.
            facts = facts.OrderBy(fact => RankOf(fact.Ref, meaning)).ToList();
            Fact about = facts[0];
            DocumentKind[] papers = person.Documents.Select(d => d.Kind).ToArray();
            var slots = new List<Slot> { Filled("fact", about) };
            if (about.Ref.Source != FactSource.Rulebook)
            {
                slots.Add(new Slot("label", _table.Text("field." + TextTable.KeyOf(about.Ref.Field))));
            }

            string[] places = { "paper", "other_paper" };
            foreach ((Fact fact, string place) in facts.Where(f => f.Ref.Source == FactSource.Document).Zip(places, (fact, place) => (fact, place)))
            {
                slots.Add(PaperOf(place, fact, papers));
            }

            if (about.Ref.Source == FactSource.Plate)
            {
                slots.Add(SpaceOf(about));
            }

            return _table.Line("claim." + TextTable.KeyOf(meaning), slots.ToArray());

            Fact Known(FactRef reference) => reference.Source == FactSource.Rulebook ? now.Desk.Rulebook[reference.Index] : person.Find(reference)!;
        }

        private static int RankOf(FactRef reference, ClaimMeaning meaning) => reference.Source switch
        {
            FactSource.Rulebook => reference.Field == FactField.RequiredDocument && meaning == ClaimMeaning.MissingDocument ? 0 : 3,
            FactSource.Document => reference.Field == FactField.Region ? 2 : 1,
            FactSource.Bag => 2,
            _ => 1,
        };
    }
}
