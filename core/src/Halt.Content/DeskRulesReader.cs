#nullable enable
using System.Collections.Generic;
using Halt.Core.Desk;
using Halt.Core.Flow;

namespace Halt.Content
{
    /// <summary>Reads content/rules/desk.json.</summary>
    internal static class DeskRulesReader
    {
        private const int Highest = 1000;

        public static DeskRules Read(ObjectReader reader)
        {
            int pressure = reader.Number("pressure_per_passenger", 1, Highest);
            IReadOnlyList<int> passengers = reader.Numbers("passengers_by_circuit", RunLayout.Circuits, 1, 20);
            DeskCosts costs = ReadCosts(reader.Object("costs"));
            var allowances = new DeskAllowances(
                reader.Number("weight_allowance_grams", 0, 100000),
                reader.Number("lean_allowance_grams", 0, 100000),
                reader.Number("height_allowance_cm", 0, 20));
            PassengerShares shares = ReadShares(reader.Object("passenger_shares"));
            string panel = reader.Text("panel_material");
            ClothesRules clothes = ReadClothes(reader.Object("clothes"));
            NumberRange belongings = reader.Range("belongings", 0, 20);
            NumberRange evidence = reader.Range("evidence_value", 1, Highest);
            NumberRange coin = reader.Range("coin_value", 1, Highest);
            IReadOnlyList<int> bonus = reader.Numbers("value_bonus_by_circuit", RunLayout.Circuits, 0, Highest);
            reader.Finish();
            return new DeskRules(pressure, passengers, costs, allowances, shares, panel, clothes, belongings, evidence, coin, bonus);
        }

        private static PassengerShares ReadShares(ObjectReader reader)
        {
            // Nobody else would be on the train without clean people, so their share is never 0.
            var shares = new PassengerShares(
                reader.Number("clean", 1, Highest),
                reader.Number("paper_fault", 0, Highest),
                reader.Number("smuggler", 0, Highest),
                reader.Number("liar", 0, Highest));
            reader.Finish();
            return shares;
        }

        private static ClothesRules ReadClothes(ObjectReader reader)
        {
            var clothes = new ClothesRules(
                reader.Texts("calm"),
                reader.Texts("warm"),
                reader.Number("warm_one_in", 1, Highest),
                reader.Text("light"),
                reader.Text("heavy"),
                reader.Range("height_voxels", 4, 100),
                reader.Range("unseen_grams", 0, 100000));
            reader.Finish();
            return clothes;
        }

        private static DeskCosts ReadCosts(ObjectReader reader)
        {
            var costs = new DeskCosts(
                reader.Number("call", 0, Highest),
                reader.Number("weigh", 0, Highest),
                reader.Number("open_bag", 0, Highest),
                reader.Number("xray", 0, Highest),
                reader.Number("cut", 0, Highest),
                reader.Number("ask", 0, Highest));
            reader.Finish();
            return costs;
        }
    }
}
