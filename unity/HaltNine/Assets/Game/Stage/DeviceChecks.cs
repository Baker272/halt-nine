#nullable enable
using System;
using System.IO;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using UnityEngine;

namespace HaltNine.Stage
{
    /// <summary>Proves on the real device that rules and saves behave as they do in the cloud tests.</summary>
    public static class DeviceChecks
    {
        public static bool PlaysTheSameRun()
        {
            ulong hash = ReplayCheck.Run();
            bool same = hash == ReplayCheck.ExpectedHash;
            Debug.Log($"Same run check: {(same ? "passed" : "FAILED")}, {hash:x16}, expected {ReplayCheck.ExpectedHash:x16}");
            return same;
        }

        /// <summary>Writes a run to storage twice, so the replace step is covered, and reads it back.</summary>
        public static bool SavesSurviveStorage(GameRules rules)
        {
            string folder = Path.Combine(Application.persistentDataPath, "device-check");
            try
            {
                var slot = new SaveSlot(new DiskSaveStorage(folder), "check");
                GameSession session = GameSession.Start(9, rules);
                session.Execute(new OpenPlatform());
                slot.SaveCheckpoint(session);
                session.Execute(new CallNextPassenger());
                slot.Save(session);
                LoadedRun? loaded = slot.Load(rules);
                bool same = loaded != null && loaded.Problem == null && loaded.Save.ReplayMatches(rules) && loaded.Session.StateHash() == session.StateHash();
                Debug.Log($"Save check: {(same ? "passed" : "FAILED")}");
                return same;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is SaveException)
            {
                Debug.LogException(e);
                return false;
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }
    }
}
