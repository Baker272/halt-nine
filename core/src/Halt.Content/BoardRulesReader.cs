#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Flow;

namespace Halt.Content
{
    /// <summary>Reads content/rules/board.json.</summary>
    internal static class BoardRulesReader
    {
        /// <summary>The names of the patterns in content, in the order of their <see cref="PatternKind"/>.</summary>
        public static readonly string[] PatternNames = { "trio", "quad", "through_line", "stack", "slant", "clean_sheet", "crossing" };

        /// <summary>The days of a first run that can have re-flips of their own.</summary>
        private const int FirstRunDays = 3;

        public static BoardRules Read(ObjectReader reader)
        {
            int pulls = reader.Number("pulls_per_train", 1, 20);
            int reflips = reader.Number("reflips_per_pull", 0, 20);
            int price = reader.Number("reflip_price", 0, 1000);
            IReadOnlyList<int> firstRun = reader.Numbers("first_run_reflips", FirstRunDays, 0, 20);
            int pins = reader.Number("pins_per_pull", 0, BoardGrid.Cells);
            int exhibitPins = reader.Number("most_exhibit_pins", 0, BoardGrid.Cells);
            int openPins = reader.Number("pins_for_open_goods", 0, BoardGrid.Cells);
            int hiddenPins = reader.Number("pins_for_hidden_goods", 0, BoardGrid.Cells);
            int bonus = reader.Number("true_suit_bonus", 0, 1000);
            int offered = reader.Number("seals_offered", 0, 10);
            int slots = reader.Number("rack_slots", 0, 20);
            IReadOnlyList<int> byCircuit = reader.Numbers("duty_by_circuit", RunLayout.Circuits, 1, 100000000);
            IReadOnlyList<int> byDay = reader.Numbers("duty_by_day_of_circuit", RunLayout.DaysPerCircuit, 1000, 10000);
            PatternValue[] patterns = ReadPatterns(reader);
            reader.Finish();
            return new BoardRules(pulls, reflips, price, firstRun, pins, exhibitPins, openPins, hiddenPins, bonus, offered, slots, byCircuit, byDay, patterns);
        }

        private static PatternValue[] ReadPatterns(ObjectReader reader)
        {
            var values = new PatternValue[PatternNames.Length];
            var found = new bool[PatternNames.Length];
            foreach (ObjectReader entry in reader.Objects("patterns"))
            {
                int index = Array.IndexOf(PatternNames, entry.Choice("pattern", PatternNames));
                if (found[index])
                {
                    entry.Report("The pattern \"" + PatternNames[index] + "\" is there twice.");
                }

                found[index] = true;
                values[index] = new PatternValue(entry.Number("proof", 0, 100000), entry.Number("weight", 1, 100000));
                entry.Finish();
            }

            for (int i = 0; i < found.Length; i++)
            {
                if (!found[i])
                {
                    reader.Report("The pattern \"" + PatternNames[i] + "\" is missing.");
                }
            }

            return values;
        }
    }
}
