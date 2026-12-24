#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Voxels;

namespace Halt.Core.Rules
{
    /// <summary>Everything the simulation reads but never changes.</summary>
    public sealed class GameRules
    {
        public GameRules(
            DeskRules desk,
            BoardRules board,
            MaterialTable materials,
            IReadOnlyList<ModelDefinition> models,
            IReadOnlyList<SealDefinition> seals,
            ulong contentHash)
        {
            Desk = desk;
            Board = board;
            Materials = materials;
            Models = models;
            Seals = seals;
            ContentHash = contentHash;
        }

        public DeskRules Desk { get; }

        public BoardRules Board { get; }

        public MaterialTable Materials { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<ModelDefinition> Models { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<SealDefinition> Seals { get; }

        /// <summary>Identifies the content these rules came from, so a save can tell that the balance has changed.</summary>
        public ulong ContentHash { get; }
    }
}
