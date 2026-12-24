#nullable enable
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Rules
{
    /// <summary>Everything the simulation reads but never changes.</summary>
    public sealed class GameRules
    {
        private readonly Dictionary<string, ModelDefinition> _modelsById = new Dictionary<string, ModelDefinition>();

        public GameRules(
            DeskRules desk,
            WorldDefinition world,
            BoardRules board,
            MaterialTable materials,
            IReadOnlyList<ModelDefinition> models,
            IReadOnlyList<SealDefinition> seals,
            ulong contentHash)
        {
            Desk = desk;
            World = world;
            Board = board;
            Materials = materials;
            Models = models;
            Seals = seals;
            ContentHash = contentHash;
            var bags = new List<ModelDefinition>();
            foreach (ModelDefinition model in models)
            {
                _modelsById.Add(model.Id, model);
                if (model.Spaces.Count > 0)
                {
                    bags.Add(model);
                }
            }

            Bags = bags;
        }

        public DeskRules Desk { get; }

        public WorldDefinition World { get; }

        public BoardRules Board { get; }

        public MaterialTable Materials { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<ModelDefinition> Models { get; }

        /// <summary>The models with room inside. Sorted by id.</summary>
        public IReadOnlyList<ModelDefinition> Bags { get; }

        /// <summary>Sorted by id.</summary>
        public IReadOnlyList<SealDefinition> Seals { get; }

        /// <summary>Identifies the content these rules came from, so a save can tell that the balance has changed.</summary>
        public ulong ContentHash { get; }

        public bool HasModel(string id) => _modelsById.ContainsKey(id);

        public ModelDefinition ModelById(string id) =>
            _modelsById.TryGetValue(id, out ModelDefinition? model) ? model : throw new KeyNotFoundException("No model is called " + id + ".");
    }
}
