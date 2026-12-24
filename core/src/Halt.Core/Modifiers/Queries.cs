#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Board;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Modifiers
{
    internal static class Queries
    {
        private const int MostPressure = 9999;
        private const int MostPulls = 20;
        private const int MostReflips = 99;

        /// <summary>
        /// Asks every area what it does to this number and works out the result. The result always
        /// lies in the range of its kind, so no pile of effects can break a run.
        /// </summary>
        public static ResolvedValue Resolve(Query query, long start, RunState state, GameRules rules)
        {
            var modifiers = new List<Modifier>();
            foreach (Area area in AreaList.All)
            {
                area.AddModifiers(query, state, rules, modifiers);
            }

            (long lowest, long highest) = RangeOf(query.Kind);
            return ResolvedValue.Of(start, modifiers, lowest, highest);
        }

        internal static (long Lowest, long Highest) RangeOf(QueryKind kind) => kind switch
        {
            QueryKind.TrainPressure => (0, MostPressure),
            QueryKind.DeskCost => (0, MostPressure),
            QueryKind.Duty => (1, Score.Ceiling),
            QueryKind.PullsPerTrain => (1, MostPulls),
            QueryKind.ReflipsPerPull => (0, MostReflips),
            QueryKind.PinsPerPull => (0, BoardGrid.Cells),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), "Give " + kind + " a range."),
        };
    }
}
