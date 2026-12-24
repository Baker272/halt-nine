#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Rules
{
    /// <summary>Everything the simulation reads but never changes.</summary>
    public sealed class GameRules
    {
        private readonly Dictionary<string, TurnedGoods[]> _turnedGoods = new Dictionary<string, TurnedGoods[]>();
        private readonly Dictionary<string, BagInterior> _emptyBags = new Dictionary<string, BagInterior>();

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
            byte panel = materials.ByKey(desk.PanelMaterial).Id;
            LightCloth = materials.ByKey(desk.Clothes.Light).Id;
            HeavyCloth = materials.ByKey(desk.Clothes.Heavy).Id;
            if (materials.DensityOf(LightCloth) >= materials.DensityOf(HeavyCloth))
            {
                throw new ArgumentException(desk.Clothes.Light + " must be lighter than " + desk.Clothes.Heavy + ".", nameof(desk));
            }

            CalmCloths = desk.Clothes.Calm.Select(key => materials.ByKey(key).Id).ToArray();
            WarmCloths = desk.Clothes.Warm.Select(key => materials.ByKey(key).Id).ToArray();
            foreach (ModelDefinition model in models)
            {
                if (model.Spaces.Count > 0)
                {
                    bags.Add(model);
                    _emptyBags.Add(model.Id, BagInterior.Of(model, materials, panel));
                }
            }

            Bags = bags;
            foreach (GoodsDefinition goods in world.Goods)
            {
                _turnedGoods.Add(goods.Term.Id, TurnedGoods.AllTurns(goods.Model.Volume, materials));
            }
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

        /// <summary>The materials that show on most clothes.</summary>
        internal IReadOnlyList<byte> CalmCloths { get; }

        /// <summary>The ones that stand out.</summary>
        internal IReadOnlyList<byte> WarmCloths { get; }

        internal byte LightCloth { get; }

        internal byte HeavyCloth { get; }

        public bool HasBag(string id) => _emptyBags.ContainsKey(id);

        /// <summary>The goods as they lie in a bag after one of the <see cref="Turns"/>.</summary>
        internal TurnedGoods Turned(PackedItem item) =>
            _turnedGoods.TryGetValue(item.GoodsId, out TurnedGoods[]? turns)
                ? turns[item.Turn]
                : throw new KeyNotFoundException("No goods are called " + item.GoodsId + ".");

        /// <summary>A bag model with its compartments closed off and nothing in it. Built once, because it takes a while.</summary>
        internal BagInterior EmptyBag(string id) =>
            _emptyBags.TryGetValue(id, out BagInterior? bag) ? bag : throw new KeyNotFoundException("No bag is called " + id + ".");
    }
}
