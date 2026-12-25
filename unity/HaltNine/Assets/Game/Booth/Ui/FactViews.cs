#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core.Desk.Facts;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Facts as things to tap. A tap picks one up to hold it against another.</summary>
    internal static class FactViews
    {
        /// <summary>One box of a paper: a label and a value.</summary>
        public static VisualElement Field(IDesk desk, Fact fact)
        {
            string label = desk.Words.Game.NameOf(fact.Ref.Field);
            if (fact.Ref.Field == FactField.Serial)
            {
                label = desk.Words.Digits(label, fact);
            }

            return Tappable(desk, fact, "field").Holding(Make.Text(label, "field-label"), Make.Text(desk.Words.Value(fact), "field-value").When(IsTyped(fact.Ref.Field), "typed"));
        }

        /// <summary>A sentence. With one fact in it the whole line can be tapped, with more each has its own place.</summary>
        public static VisualElement Sentence(IDesk desk, TextLine line, string look = "sentence")
        {
            TextPart[] facts = line.Parts.Where(part => part.Fact != null).ToArray();
            if (facts.Length == 0)
            {
                return Make.Text(line.ToString(), "body");
            }

            // A plate line names its place and its shadow, and both are the same fact.
            if (facts.All(part => part.Fact!.Ref.Equals(facts[0].Fact!.Ref)))
            {
                return Tappable(desk, facts[0].Fact!, look).Holding(Make.Text(line.ToString(), "sentence-text"));
            }

            VisualElement row = Make.Box("mixed");
            foreach (TextPart part in line.Parts)
            {
                row.Add(part.Fact is { } fact
                    ? Tappable(desk, fact, "chip").Holding(Make.Text(part.Text, "sentence-text"))
                    : Make.Text(part.Text.Trim(), "sentence-text"));
            }

            return row;
        }

        /// <summary>A sheet with a heading and its facts in two columns.</summary>
        public static VisualElement Sheet(IDesk desk, string title, IEnumerable<Fact> facts, string look = "paper-plain")
        {
            VisualElement grid = Make.Box("fields");
            foreach (Fact fact in facts)
            {
                grid.Add(Field(desk, fact));
            }

            return Make.Box("sheet", look).Holding(Make.Text(title, "sheet-title", "tab-title"), grid);
        }

        /// <summary>Numbers and dates are typed into the form, so digits stand under digits.</summary>
        private static bool IsTyped(FactField field) => field is FactField.Issued or FactField.Expires or FactField.Serial
            or FactField.Height or FactField.StayDays or FactField.Weight;

        private static VisualElement Tappable(IDesk desk, Fact fact, string look) =>
            Make.Tap(() => desk.Change(view => view.Toggle(fact.Ref)), look)
                .When(desk.View.IsSelected(fact.Ref), "selected")
                .Explained(desk, () => desk.Words.Game.About(fact.Ref.Field));
    }
}
