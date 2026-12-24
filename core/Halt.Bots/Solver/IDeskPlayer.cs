#nullable enable
using System.Collections.Generic;
using Halt.Core;

namespace Halt.Bots.Solver
{
    /// <summary>Someone who works the desk. One player may work many trains at the same time, so it keeps nothing between them.</summary>
    public interface IDeskPlayer
    {
        /// <summary>Stamps everyone on the train that stands at the platform.</summary>
        IReadOnlyList<SolvedCase> PlayTrain(Simulation run);
    }
}
