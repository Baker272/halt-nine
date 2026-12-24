#nullable enable
namespace Halt.Core.Saves
{
    /// <summary>What came out of a save slot, and whether anything went wrong on the way.</summary>
    public sealed class LoadedRun
    {
        internal LoadedRun(GameSession session, int backup, bool lostCommands, SaveException? problem)
        {
            Session = session;
            Backup = backup;
            LostCommands = lostCommands;
            Problem = problem;
        }

        public GameSession Session { get; }

        /// <summary>0 for the current save, otherwise the number of the backup that was used.</summary>
        public int Backup { get; }

        /// <summary>True when the commands since the last snapshot had to be dropped.</summary>
        public bool LostCommands { get; }

        /// <summary>
        /// The first problem met while loading, or null. The run is safe to play. Development
        /// builds must show this loudly, because a replay mismatch is always a bug.
        /// </summary>
        public SaveException? Problem { get; }
    }
}
