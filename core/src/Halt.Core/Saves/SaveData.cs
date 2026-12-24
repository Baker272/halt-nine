#nullable enable
using System.Collections.Generic;
using Halt.Core.Commands;

namespace Halt.Core.Saves
{
    /// <summary>A snapshot plus every accepted command since it was taken.</summary>
    public sealed class SaveData
    {
        internal SaveData(ulong contentHash, byte[] snapshot, IReadOnlyList<Command> journal, ulong stateHash)
        {
            ContentHash = contentHash;
            Snapshot = snapshot;
            Journal = journal;
            StateHash = stateHash;
        }

        public ulong ContentHash { get; }

        public IReadOnlyList<Command> Journal { get; }

        /// <summary>The state after the last command, used to prove that the replay matched.</summary>
        public ulong StateHash { get; }

        internal byte[] Snapshot { get; }
    }
}
