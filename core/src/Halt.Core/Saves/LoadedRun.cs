#nullable enable
namespace Halt.Core.Saves
{
    /// <summary>What came out of a save slot, and whether anything went wrong on the way.</summary>
    public sealed class LoadedRun
    {
        internal LoadedRun(GameSession session, SaveData save, int backup, SaveException? problem, byte[]? viewData)
        {
            Session = session;
            Save = save;
            Backup = backup;
            Problem = problem;
            ViewData = viewData;
        }

        public GameSession Session { get; }

        /// <summary>Development builds check <see cref="SaveData.ReplayMatches"/> on this and complain loudly.</summary>
        public SaveData Save { get; }

        /// <summary>0 for the current save, otherwise the number of the backup that was used.</summary>
        public int Backup { get; }

        /// <summary>Why a newer save could not be used, or null.</summary>
        public SaveException? Problem { get; }

        /// <summary>What the view stored for exactly this state, or null. See <see cref="SaveSlot.SaveViewData"/>.</summary>
        public byte[]? ViewData { get; }
    }
}
