#nullable enable
using System.Collections.Generic;
using Halt.Core.Areas;
using Halt.Core.Rules;
using Halt.Core.State;

namespace Halt.Core.Modifiers
{
    internal static class Queries
    {
        /// <summary>Asks every area what it does to this number and works out the result.</summary>
        public static ResolvedValue Resolve(Query query, int start, RunState state, GameRules rules)
        {
            var modifiers = new List<Modifier>();
            foreach (Area area in AreaList.All)
            {
                area.AddModifiers(query, state, rules, modifiers);
            }

            return ResolvedValue.Of(start, modifiers);
        }
    }
}
