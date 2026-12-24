#nullable enable
using Halt.Core.Rules;
using Halt.Core.Serialization;

namespace Halt.Core.Saves
{
    /// <summary>
    /// The run as it is now, plus how it got here since the last checkpoint. Loading uses only the
    /// first. The rest lets tests and development builds prove that a replay gives the same run.
    /// </summary>
    public sealed class SaveData
    {
        internal SaveData(int rulesVersion, ulong contentHash, byte[] snapshot, byte[] checkpoint, int commandCount, byte[] commands)
        {
            RulesVersion = rulesVersion;
            ContentHash = contentHash;
            Snapshot = snapshot;
            Checkpoint = checkpoint;
            CommandCount = commandCount;
            Commands = commands;
        }

        public int RulesVersion { get; }

        public ulong ContentHash { get; }

        /// <summary>How many commands were carried out since the last checkpoint.</summary>
        public int CommandCount { get; }

        internal byte[] Snapshot { get; }

        internal byte[] Checkpoint { get; }

        /// <summary>Kept as bytes, so nothing can change a command after it ran.</summary>
        internal byte[] Commands { get; }

        /// <summary>
        /// Plays the commands again from the checkpoint. False means a rule is not deterministic,
        /// which is always a bug. True when the rules or content changed since, because then a
        /// different result is expected.
        /// </summary>
        public bool ReplayMatches(GameRules rules)
        {
            if (RulesVersion != Simulation.RulesVersion || ContentHash != rules.ContentHash)
            {
                return true;
            }

            try
            {
                Simulation replay = Simulation.FromSnapshot(Checkpoint, rules);
                var reader = new StateReader(Commands);
                for (int i = 0; i < CommandCount; i++)
                {
                    if (!replay.Execute(Areas.AreaList.ReadCommand(reader)).Accepted)
                    {
                        return false;
                    }
                }

                reader.ExpectEnd();
                return replay.StateHash() == Hash64.Of(Snapshot);
            }
            catch (DataFormatException)
            {
                return false;
            }
        }
    }
}
