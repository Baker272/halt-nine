#nullable enable
using System;
using Halt.Core;
using Halt.Core.Commands;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Holds the run and saves it after every accepted command, so that a kill loses nothing. The
    /// scene never touches the session itself.
    /// </summary>
    internal sealed partial class RunKeeper
    {
        private const string SlotName = "run";

        /// <summary>This lies in the storage as soon as somebody has seen a whole train.</summary>
        private const string PlayedBefore = "played-before";

        private readonly GameRules _rules;
        private readonly ISaveStorage _storage;
        private SaveSlot _slot;
        private GameSession _session;

        /// <summary>False while a test build plays a debug run, which must leave no trace for the real ones.</summary>
        private bool _isReal = true;

        /// <summary>
        /// Goes on with the saved run. When there is none that works, a new one starts.
        /// </summary>
        /// <exception cref="SaveException">A newer game wrote the save. It is left as it is.</exception>
        public RunKeeper(GameRules rules, ISaveStorage storage, ulong seedForNewRun)
        {
            _rules = rules;
            _storage = storage;
            _slot = new SaveSlot(storage, SlotName);
            LoadedRun? loaded = Load(storage);
            if (loaded != null)
            {
                _session = loaded.Session;
                ViewData = loaded.ViewData;
            }
            else
            {
                _session = NewRun(seedForNewRun);
                _slot.SaveCheckpoint(_session);
            }

            Now = _session.Observe();
            NoteProgress();
        }

        /// <summary>There was a run that nobody could read. Its files were put aside, and a new run began.</summary>
        public bool LostOldRun { get; private set; }

        public Observation Now { get; private set; }

        /// <summary>What the view stored for the loaded state, or null.</summary>
        public byte[]? ViewData { get; private set; }

        public ulong StateHash => _session.StateHash();

        public CommandResult Do(Command command)
        {
            CommandResult result = _session.Execute(command);
            if (!result.Accepted)
            {
                return result;
            }

            Phase before = Now.Phase;
            Now = _session.Observe();
            NoteProgress();
            if (Now.Phase != before)
            {
                _slot.SaveCheckpoint(_session);
            }
            else
            {
                _slot.Save(_session);
            }

            return result;
        }

        public void StartAgain(ulong seed)
        {
            _session = NewRun(seed);
            KeepDebugging();
            _slot.SaveCheckpoint(_session);
            ViewData = null;
            Now = _session.Observe();
        }

        public void SaveView(byte[] viewData) => _slot.SaveViewData(_session, viewData);

        /// <summary>For tests: a storage in which the first run is long over.</summary>
        internal static void MarkAsPlayed(ISaveStorage storage) => storage.Write(PlayedBefore, new byte[] { 1 });

        /// <summary>The first run ever teaches the desk. It stays the first until one train has left.</summary>
        private GameSession NewRun(ulong seed) =>
            GameSession.Start(seed, _rules, new RunOptions(isFirstRun: !LostOldRun && _storage.Read(PlayedBefore) == null));

        /// <summary>Only test builds have a body for this. A new run after a debug run is a debug run too.</summary>
        partial void KeepDebugging();

        private void NoteProgress()
        {
            if (!_isReal)
            {
                return;
            }

            bool hasSeenATrain = Now.Day > 1 || (Now.Phase != Phase.Dawn && Now.Phase != Phase.Train);
            if (hasSeenATrain && _storage.Read(PlayedBefore) == null)
            {
                MarkAsPlayed(_storage);
            }
        }

        private LoadedRun? Load(ISaveStorage storage)
        {
            try
            {
                LoadedRun? loaded = _slot.Load(_rules);
                if (loaded?.Problem != null)
                {
                    Debug.LogWarning("A backup of the run was used: " + loaded.Problem.Message);
                }

                return loaded;
            }
            catch (SaveException e) when (e.Problem == SaveProblem.Damaged)
            {
                Debug.LogWarning("No save could be read, so a new run starts: " + e.Message);
                PutAside(storage);
                LostOldRun = true;
                return null;
            }
        }

        /// <summary>Copies the files of the slot under names that no run uses, so that they can still be looked at.</summary>
        private static void PutAside(ISaveStorage storage)
        {
            int number = 1;
            while (storage.Read(SlotName + ".aside" + number + ".hsav") != null)
            {
                number++;
            }

            for (int backup = 0; backup <= SaveSlot.Backups; backup++)
            {
                string part = backup == 0 ? "" : ".backup" + backup;
                byte[]? file = storage.Read(SlotName + part + ".hsav");
                if (file != null)
                {
                    storage.Write(SlotName + ".aside" + number + part + ".hsav", file);
                }
            }
        }
    }
}
