#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Facts;
using Halt.Core.Rules;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// A set of facts about one passenger with today's rulebook beside it. Detectors get this and
    /// nothing else, so they can never look at the truth.
    /// </summary>
    internal sealed class Inspection
    {
        public Inspection(IReadOnlyList<DocumentKind> papers, IReadOnlyList<Fact> facts, IReadOnlyList<Fact> rulebook)
        {
            Papers = papers;
            Facts = facts;
            Rulebook = rulebook;
        }

        /// <summary>The kind of each paper, by its place in the stack.</summary>
        public IReadOnlyList<DocumentKind> Papers { get; }

        public IReadOnlyList<Fact> Facts { get; }

        public IReadOnlyList<Fact> Rulebook { get; }

        /// <summary>Everything a player could find out with every tool.</summary>
        public static Inspection Of(PersonRecord person, BagContents bag, IReadOnlyList<Fact> rulebook, GameRules rules)
        {
            var papers = new DocumentKind[person.Documents.Count];
            for (int i = 0; i < papers.Length; i++)
            {
                papers[i] = person.Documents[i].Kind;
            }

            List<Fact> facts = CaseFacts.Free(person);
            facts.AddRange(CaseFacts.OnTheScale(bag));
            facts.AddRange(CaseFacts.ExpectedOnTheScale(bag));
            facts.AddRange(CaseFacts.Shadows(bag.Interior, bag.Whole, rules.Materials));
            for (int i = 0; i < bag.Record.Items.Count; i++)
            {
                facts.Add(CaseFacts.Goods(bag.Record.Items[i], bag.HidingPlaceOf(i)));
            }

            return new Inspection(papers, facts, rulebook);
        }

        /// <summary>Null when the passenger has no such paper.</summary>
        public Fact? OnPaper(DocumentKind kind, FactField field) => OnPapers(field).Find(f => Papers[f.Ref.Index] == kind);

        /// <summary>The same detail from every paper that has it.</summary>
        public List<Fact> OnPapers(FactField field) => From(FactSource.Document, field);

        /// <summary>What they said about it on stepping up.</summary>
        public Fact? Said(FactField field) => FactList.Find(Facts, new FactRef(FactSource.Answer, 0, field));

        public List<Fact> From(FactSource source, FactField field)
        {
            var found = new List<Fact>();
            foreach (Fact fact in Facts)
            {
                if (fact.Ref.Source == source && fact.Ref.Field == field)
                {
                    found.Add(fact);
                }
            }

            return found;
        }

        /// <summary>The first line of this kind about this subject.</summary>
        public Fact? Line(FactField field, string subject = "")
        {
            foreach (Fact line in Rulebook)
            {
                if (line.Ref.Field == field && line.Subject == subject)
                {
                    return line;
                }
            }

            return null;
        }

        /// <summary>The line of this kind that names this value.</summary>
        public Fact? LineWith(FactField field, FactValue value)
        {
            foreach (Fact line in Rulebook)
            {
                if (line.Ref.Field == field && line.Value.Equals(value))
                {
                    return line;
                }
            }

            return null;
        }
    }
}
