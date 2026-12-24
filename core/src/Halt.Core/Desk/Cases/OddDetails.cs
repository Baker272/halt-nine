#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Desk.Facts;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.World;

namespace Halt.Core.Desk.Cases
{
    /// <summary>
    /// Gives some people one detail that looks wrong until the rulebook clears it. Guilty people get
    /// them as often as honest ones, so an odd detail says nothing.
    /// </summary>
    internal static class OddDetails
    {
        private const int PercentOdd = 40;
        private const int Hundred = 100;

        public static void Add(CaseDraft draft, int today, RandomStream random, GameRules rules, bool mayHaveSlip)
        {
            if (random.Range(0, Hundred) >= PercentOdd)
            {
                return;
            }

            var odd = new List<Action> { ChangeHat, UseUpGraceDays };
            if (rules.Desk.Allowances.Height > 0)
            {
                odd.Add(GrowALittle);
            }

            if (rules.Desk.Allowances.Weight > 0)
            {
                odd.Add(MisjudgeTheWeight);
            }

            if (mayHaveSlip && !draft.Has(DocumentKind.MedicalSlip))
            {
                odd.Add(() => CaseBuilder.AddSlip(draft, today, random));
            }

            random.Pick(odd)();

            void ChangeHat() => draft.Passport[FactField.Hat] = FactValue.Of(FactKind.Hat, random.Pick(rules.World.People.Hats).Id);

            void UseUpGraceDays()
            {
                foreach (Region region in rules.World.Regions)
                {
                    if (region.Term.Id == draft.Passport[FactField.Region].Text)
                    {
                        draft.Passport[FactField.Expires] = FactValue.Of(FactKind.Date, today - random.Range(0, region.GraceDays + 1));
                    }
                }
            }

            void GrowALittle()
            {
                int difference = random.Range(1, rules.Desk.Allowances.Height + 1);
                int height = draft.Face[FactField.Height].Number;
                draft.Passport[FactField.Height] = FactValue.Of(FactKind.Height, random.Range(0, 2) == 0 ? height - difference : height + difference);
            }

            void MisjudgeTheWeight()
            {
                int grams = checked((int)CaseBuilder.Weigh(draft, rules));
                int difference = random.Range(1, rules.Desk.Allowances.Weight + 1);
                draft.Paper(DocumentKind.FreightWaybill)[FactField.Weight] =
                    FactValue.Of(FactKind.Weight, random.Range(0, 2) == 0 ? grams - difference : grams + difference);
            }
        }
    }
}
