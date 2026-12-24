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
    internal sealed class RunKeeper
    {
        private const string SlotName = "run";

        private readonly GameRules _rules;
        private readonly SaveSlot _slot;
        private GameSession _session;

        /// <summary>
        /// Goes on with the saved run. When there is none that works, a new one starts.
        /// </summary>
        /// <exception cref="SaveException">A newer game wrote the save. It is left as it is.</exception>
        public RunKeeper(GameRules rules, ISaveStorage storage, ulong seedForNewRun)
        {
            _rules = rules;
            _slot = new SaveSlot(storage, SlotName);
            LoadedRun? loaded = Load(storage);
            if (loaded != null)
            {
                _session = loaded.Session;
                ViewData = loaded.ViewData;
            }
            else
            {
                _session = GameSession.Start(seedForNewRun, rules);
                _slot.SaveCheckpoint(_session);
            }

            Now = _session.Observe();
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
            _session = GameSession.Start(seed, _rules);
            _slot.SaveCheckpoint(_session);
            ViewData = null;
            Now = _session.Observe();
        }

        public void SaveView(byte[] viewData) => _slot.SaveViewData(_session, viewData);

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
