#nullable enable
namespace Halt.Core.Modifiers
{
    /// <summary>
    /// Numbers that seals, jobs, buildings, conditions, Auditors or deals can change. Add one here
    /// when a rule needs it, then ask through <see cref="Queries"/>.
    /// </summary>
    public enum Query
    {
        /// <summary>The Pressure a train arrives with.</summary>
        TrainPressure,
    }
}
