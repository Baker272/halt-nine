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
            int allowance = reader.Number("weight_allowance_grams", 0, 100000);
            string panel = reader.Text("panel_material");
            NumberRange belongings = reader.Range("belongings", 0, 20);
            NumberRange evidence = reader.Range("evidence_value", 1, Highest);
            NumberRange coin = reader.Range("coin_value", 1, Highest);
            IReadOnlyList<int> bonus = reader.Numbers("value_bonus_by_circuit", RunLayout.Circuits, 0, Highest);
            reader.Finish();
            return new DeskRules(pressure, passengers, costs, allowance, panel, belongings, evidence, coin, bonus);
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
