#nullable enable
using System.Collections.Generic;

namespace Halt.Core.Board
{
    /// <summary>The flaps the player owns, as they can look them up at any time.</summary>
    public sealed class FlapsView
    {
        internal FlapsView(FlapStock flaps)
        {
            Pool = flaps.Pool.ToArray();
            Evidence = flaps.Evidence.ToArray();
        }

        public IReadOnlyList<Flap> Pool { get; }

        public IReadOnlyList<Flap> Evidence { get; }
    }
}
