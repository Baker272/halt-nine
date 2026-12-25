#nullable enable
using System;
using Halt.Core.Rules;

namespace Halt.Core.Saves
{
    /// <summary>One saved run with three rolling backups.</summary>
    public sealed partial class SaveSlot
    {
        public const int Backups = 3;

        public const int MaxViewDataSize = 64 * 1024;

        private readonly ISaveStorage _storage;
        private readonly string _name;

        public SaveSlot(ISaveStorage storage, string name)
        {
            _storage = storage;
            _name = name;
        }

        /// <summary>Call after every command, so a kill loses at most one action.</summary>
        public void Save(GameSession session)
        {
            KeepRunsApart(session);
            _storage.Write(CurrentName, SaveCodec.Encode(session.ToSave()));
        }

        /// <summary>Call at phase boundaries. Keeps the previous save as a backup, then starts a fresh command list.</summary>
        public void SaveCheckpoint(GameSession session)
        {
            KeepRunsApart(session);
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

        /// <summary>
        /// Stores what the view wants to find again and the rules do not know, such as where papers
        /// lie. It only comes back together with this exact state, so call it after <see cref="Save"/>
        /// and again when things on the desk have come to rest.
        /// </summary>
        public void SaveViewData(GameSession session, byte[] viewData)
        {
            if (viewData.Length > MaxViewDataSize)
            {
                throw new ArgumentException("View data can hold at most " + MaxViewDataSize + " bytes.", nameof(viewData));
            }

            _storage.Write(ViewName, ViewDataCodec.Encode(session.StateHash(), viewData));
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
                    GameSession session = GameSession.Resume(save, rules);
                    KeepRunsApart(session);
                    byte[]? view = _storage.Read(ViewName);
                    byte[]? viewData = view == null ? null : ViewDataCodec.Decode(view, session.StateHash());
                    return new LoadedRun(session, save, backup, problem, viewData);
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

        /// <summary>Test builds have a body for this. It throws when a debug run and a real run would mix.</summary>
        partial void KeepRunsApart(GameSession session);

        private string CurrentName => _name + ".hsav";

        private string ViewName => _name + ".view";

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
