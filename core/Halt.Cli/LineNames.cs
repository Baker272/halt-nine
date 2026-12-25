#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;

namespace Halt.Cli
{
    /// <summary>
    /// A name to type for each line of the rulebook, such as stop-tallow-quay. It comes from what the line
    /// is about, never from its place, so it is the same on every day that has the line.
    /// </summary>
    internal static class LineNames
    {
        public static string NameOf(Fact line)
        {
            string word = WordFor(line.Ref.Field);
            string about = line.Subject.Length > 0 ? line.Subject : line.Ref.Field switch
            {
                FactField.RequiredDocument => Words(((DocumentKind)line.Value.Number).ToString()),
                FactField.StampOrder => Words(((Verdict)line.Value.Number).ToString()),
                FactField.Stop => line.Value.Text,
                FactField.ForbiddenClassA => line.Value.Text,
                FactField.ForbiddenClassB => line.Value.Text,
                _ => "",
            };
            return about.Length == 0 ? word : word + "-" + about.Substring(about.LastIndexOf('.') + 1).Replace('_', '-');
        }

        public static Fact? Find(string name, IReadOnlyList<Fact> rulebook)
        {
            foreach (Fact line in rulebook)
            {
                if (string.Equals(NameOf(line), name, StringComparison.OrdinalIgnoreCase))
                {
                    return line;
                }
            }

            return null;
        }

        private static string WordFor(FactField field) => field switch
        {
            FactField.RequiredDocument => "needs",
            FactField.SealShape => "seal",
            FactField.ClosedOn => "closed",
            FactField.SerialMultiple => "serial",
            FactField.GraceDays => "grace",
            FactField.Landmark => "sight",
            FactField.DaysPerMonth => "month",
            FactField.MonthsPerYear => "year",
            FactField.FreeToChange => "may-change",
            FactField.HeightAllowance => "height",
            FactField.WeightAllowance => "weight",
            FactField.LeanAllowance => "lean",
            FactField.ShadowAllowance => "hiding-places",
            FactField.ForbiddenClassA => "forbidden",
            FactField.ForbiddenClassB => "forbidden",
            FactField.PapersToBackAStory => "story-backing",
            FactField.StampOrder => "order",
            _ => Words(field.ToString()),
        };

        /// <summary>StampForPapers becomes stamp-for-papers.</summary>
        private static string Words(string name)
        {
            var words = new System.Text.StringBuilder();
            foreach (char letter in name)
            {
                if (char.IsUpper(letter) && words.Length > 0)
                {
                    words.Append('-');
                }

                words.Append(char.ToLowerInvariant(letter));
            }

            return words.ToString();
        }
    }
}
