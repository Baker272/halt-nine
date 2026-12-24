#nullable enable
using Halt.Core.Serialization;

namespace Halt.Core
{
    /// <summary>
    /// What a run is told when it starts, beside its seed. It is stored with the run and never
    /// changes, so that the same seed, options and commands always give the same run.
    /// </summary>
    public sealed class RunOptions
    {
        /// <summary>Raise this whenever <see cref="Write"/> changes, even when the size stays the same.</summary>
        internal const ushort LayoutVersion = 1;

        public RunOptions(bool isFirstRun = false)
        {
            IsFirstRun = isFirstRun;
        }

        /// <summary>A run like any other.</summary>
        public static RunOptions Default { get; } = new RunOptions();

        /// <summary>
        /// True for the very first run of a player. Its first day has a cast that teaches the desk. In
        /// a later run that would give people away.
        /// </summary>
        public bool IsFirstRun { get; }

        internal void Write(StateWriter writer) => writer.WriteBool(IsFirstRun);

        internal static RunOptions Read(StateReader reader) => new RunOptions(reader.ReadBool());
    }
}
