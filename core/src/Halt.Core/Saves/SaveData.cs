#nullable enable
namespace Halt.Core.Saves
{
    /// <summary>A snapshot plus every accepted command since it was taken.</summary>
    public sealed class SaveData
    {
        internal SaveData(int rulesVersion, ulong contentHash, byte[] snapshot, int commandCount, byte[] commands, ulong stateHash)
        {
            RulesVersion = rulesVersion;
            ContentHash = contentHash;
            Snapshot = snapshot;
            CommandCount = commandCount;
            Commands = commands;
            StateHash = stateHash;
        }

        public int RulesVersion { get; }

        public ulong ContentHash { get; }

        public int CommandCount { get; }

        /// <summary>The state after the last command, used to prove that the replay matched.</summary>
        public ulong StateHash { get; }

        internal byte[] Snapshot { get; }

        /// <summary>The commands as bytes, so nothing can change them after they ran.</summary>
        internal byte[] Commands { get; }
    }
}
