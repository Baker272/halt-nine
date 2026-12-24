#nullable enable
using Halt.Core.Rules;

namespace Halt.Core.Saves
{
    /// <summary>One saved run with three rolling backups.</summary>
    public sealed class SaveSlot
    {
        public const int Backups = 3;

        private readonly ISaveStorage _storage;
        private readonly string _name;

        public SaveSlot(ISaveStorage storage, string name)
        {
            _storage = storage;
            _name = name;
        }

        /// <summary>Call after every command, so a kill loses at most one action.</summary>
        public void Save(GameSession session) => _storage.Write(CurrentName, SaveCodec.Encode(session.ToSave()));

        /// <summary>Call at phase boundaries. Keeps the previous save as a backup, then starts a fresh snapshot.</summary>
        public void SaveCheckpoint(GameSession session)
        {
            byte[]? current = _storage.Read(CurrentName);
            if (current != null && IsReadable(current))
            {
                for (int i = Backups; i > 1; i--)
                {
                    byte[]? newer = _storage.Read(BackupName(i - 1));
                    if (newer != null)
                    {
                        _storage.Write(BackupName(i), newer);
                    }
                }

                _storage.Write(BackupName(1), current);
            }

            session.Checkpoint();
            Save(session);
        }

        /// <summary>Loads the newest save that works. Returns null when there is no save at all.</summary>
        /// <exception cref="SaveException">
        /// A newer game wrote the save, or there are saves but none of them can be used.
        /// </exception>
        public LoadedRun? Load(GameRules rules)
        {
            SaveException? problem = null;
            for (int backup = 0; backup <= Backups; backup++)
            {
                byte[]? file = _storage.Read(backup == 0 ? CurrentName : BackupName(backup));
                if (file == null)
                {
                    continue;
                }

                try
                {
                    SaveData save = SaveCodec.Decode(file);
                    try
                    {
                        return new LoadedRun(GameSession.Resume(save, rules), backup, lostCommands: false, problem);
                    }
                    catch (SaveException e) when (e.Problem == SaveProblem.ReplayMismatch)
                    {
                        // This snapshot is newer than any backup, so it is the best way on.
                        return new LoadedRun(GameSession.ResumeSnapshot(save, rules), backup, lostCommands: true, problem ?? e);
                    }
                }
                catch (SaveException e) when (e.Problem == SaveProblem.Damaged)
                {
                    problem ??= e;
                }
            }

            if (problem != null)
            {
                throw problem;
            }

            return null;
        }

        private string CurrentName => _name + ".hsav";

        private string BackupName(int number) => _name + ".backup" + number + ".hsav";

        private static bool IsReadable(byte[] file)
        {
            try
            {
                SaveCodec.Decode(file);
                return true;
            }
            catch (SaveException)
            {
                return false;
            }
        }
    }
}
