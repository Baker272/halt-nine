#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Facts as things to tap. A tap picks one up to hold it against another.</summary>
    internal static class FactViews
    {
        public static VisualElement Field(IDesk desk, Fact fact, bool isWide = false)
        {
            VisualElement field = Tappable(desk, fact, "field").When(isWide, "field-wide");
            return field.Holding(Make.Text(desk.Words.Label(fact), "field-label"), Make.Text(desk.Words.Value(fact), "field-value"));
        }

        public static VisualElement Sentence(IDesk desk, Fact fact, string text) =>
            Tappable(desk, fact, "sentence").Holding(Make.Text(text, "sentence-text"));

        /// <summary>A sheet with a heading and its facts in two columns.</summary>
        public static VisualElement Sheet(IDesk desk, string title, IEnumerable<Fact> facts)
        {
            VisualElement grid = Make.Box("fields");
            foreach (Fact fact in facts)
            {
                bool isWide = fact.Ref.Field == FactField.Name || fact.Ref.Field == FactField.Serial;
                grid.Add(Field(desk, fact, isWide));
            }

            return Make.Box("sheet").Holding(Make.Text(title, "sheet-title"), grid);
        }

        private static VisualElement Tappable(IDesk desk, Fact fact, string look) =>
            Make.Tap(() => desk.Change(view => view.Toggle(fact.Ref)), look).When(desk.View.IsSelected(fact.Ref), "selected");
    }
}
