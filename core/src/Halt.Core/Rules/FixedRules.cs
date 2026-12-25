#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Voxels;
using Halt.Core.World;

namespace Halt.Core.Rules
{
    /// <summary>
    /// A tiny world with frozen numbers, so that tuning the real content never moves the answer of
    /// <see cref="ReplayCheck"/>. The tests use it too, because its bags are small and fast.
    /// </summary>
    internal static class FixedRules
    {
        private const byte Shell = 1;
        private const byte Panel = 2;
        private const byte Cloth = 3;
        private const byte Tin = 4;
        private const byte Fog = 5;
        private const byte Wire = 6;

        public static GameRules Create(int pressurePerPassenger = 11, int callCost = 2, ulong contentHash = 1, PassengerShares? shares = null)
        {
            var materials = new MaterialTable(new[]
            {
                Material(Shell, "shell", density: 50, hardness: 60),
                Material(Panel, "panel", density: 15, hardness: 10),
                Material(Cloth, "cloth", density: 20, hardness: 10),
                Material(Tin, "tin", density: 150, hardness: 140),
                Material(Fog, "fog", density: 120, hardness: 60, ContrabandClass.A),
                Material(Wire, "wire", density: 200, hardness: 150, ContrabandClass.B),
            });
            ModelDefinition[] models =
            {
                Bag(), Block("coat", 10, 8, 4, Cloth), Block("fog", 4, 5, 2, Fog), Block("pot", 5, 6, 5, Tin), Block("scarf", 7, 4, 5, Cloth), Block("wire", 6, 3, 2, Wire),
            };
            var goods = new GoodsDefinition[models.Length - 1];
            for (int i = 0; i < goods.Length; i++)
            {
                string name = models[i + 1].Id.Substring("model.".Length);
                goods[i] = GoodsDefinition.Of(new Term("goods." + name, name), models[i + 1], materials);
            }

            return new GameRules(
                new DeskRules(
                    pressurePerPassenger,
                    new[] { 4, 5, 5, 6, 6, 6 },
                    new DeskCosts(callCost, weigh: 1, openBag: 1, xRay: 3, cut: 2, ask: 1),
                    new DeskAllowances(weight: 60, lean: 60, height: 2),
                    shares ?? new PassengerShares(clean: 1, paperFault: 1, smuggler: 1, liar: 1),
                    "panel",
                    new ClothesRules(new[] { "cloth", "panel" }, new[] { "shell" }, warmOneIn: 6, light: "panel", heavy: "shell", height: new NumberRange(5, 6), unseenGrams: new NumberRange(200, 330)),
                    new NumberRange(1, 3),
                    new NumberRange(4, 7),
                    new NumberRange(4, 6),
                    new[] { 0, 0, 1, 1, 2, 2 },
                    new[] { Verdict.Pass, Verdict.Refuse, Verdict.Detain, Verdict.Settle, Verdict.Seal }),
                World(goods),
                new BoardRules(
                    pullsPerTrain: 3,
                    reflipsPerPull: 2,
                    reflipPrice: 6,
                    firstRunReflips: new[] { 1 },
                    pinsPerPull: 3,
                    mostExhibitPins: 2,
                    trueSuitBonus: 2,
                    sealsOffered: 3,
                    rackSlots: 5,
                    dutyByCircuit: new[] { 800, 3600, 13000, 42000, 95000, 160000 },
                    dutyByDayOfCircuit: new[] { 1000, 1400, 2000 },
                    patterns: new[]
                    {
                        new PatternValue(10, 1), new PatternValue(30, 3), new PatternValue(60, 6), new PatternValue(10, 1),
                        new PatternValue(15, 2), new PatternValue(30, 2), new PatternValue(40, 4),
                    }),
                materials,
                models,
                new[]
                {
                    Seal("seal.a", new ProofPerFlap(Suit.Paper, 4), new WeightPerPattern(null, 1)),
                    Seal("seal.b", new PinnedValueAgain(2), new TimesIfSuitsScore(3, 1250)),
                    Seal("seal.c", new WeightPerPatternInRow(1, 3), new TimesOnPull(3, 2000)),
                    Seal("seal.d", new WeightPerPattern(PatternKind.Slant, 3)),
                },
                contentHash);
        }

        private static WorldDefinition World(GoodsDefinition[] goods) => new WorldDefinition(
            new[]
            {
                new Region(Name("region.north"), Name("shape.bell"), closedWeekday: 1, serialMultiple: 3, graceDays: 0),
                new Region(Name("region.south"), Name("shape.key"), closedWeekday: 4, serialMultiple: 7, graceDays: 4),
            },
            new[]
            {
                new Place(Name("place.hill"), isOnLine: true, Name("landmark.clock")),
                new Place(Name("place.lake"), isOnLine: true, Name("landmark.pier")),
                new Place(Name("place.moor"), isOnLine: false, Name("landmark.stone")),
            },
            new[] { new Purpose(Name("purpose.repairs"), isWork: true), new Purpose(Name("purpose.family"), isWork: false) },
            new PeopleDefinition(
                new[] { "Ada", "Bram", "Cleo" },
                new[] { new FamilyName("Marrow", "Morrow"), new FamilyName("Tallis", "Talis") },
                new[] { Name("hat.none"), Name("hat.cap") },
                new[] { Name("scar.none"), Name("scar.chin") },
                150,
                195,
                new[] { "rig.short", "rig.tall" }),
            goods,
            new[]
            {
                new DayTheme(Name("theme.lake"), Some("purpose.family"), Some("place.lake"), Some("goods.coat"), Odds.Even, Some("hat.none")),
                new DayTheme(Name("theme.work"), Some("purpose.repairs"), Odds.Even, Some("goods.pot"), Some("model.bag"), Some("hat.cap")),
            });

        /// <summary>This one is four times as likely as each of the others.</summary>
        private static Odds Some(string id) => new Odds(new Dictionary<string, int> { [id] = 4 * Odds.UsualWeight });

        private static Term Name(string id) => new Term(id, id.Substring(id.IndexOf('.') + 1));

        private static SealDefinition Seal(string id, params SealEffect[] effects) =>
            new SealDefinition(id, id, id, 1, "common", effects, null, false);

        private static ModelDefinition Bag()
        {
            var volume = new VoxelVolume(24, 20, 14);
            volume.Fill(volume.Bounds, Shell);
            volume.Fill(new VoxelBox(2, 1, 1, 22, 19, 13), VoxelVolume.Air);
            return new ModelDefinition("model.bag", 10, volume, new[]
            {
                new ModelSpace("main", isHiding: false, new VoxelBox(2, 5, 3, 22, 19, 13)),
                new ModelSpace("bottom", isHiding: true, new VoxelBox(2, 1, 1, 22, 5, 13)),
                new ModelSpace("front", isHiding: true, new VoxelBox(2, 5, 1, 22, 19, 3)),
            });
        }

        private static ModelDefinition Block(string name, int sizeX, int sizeY, int sizeZ, byte material)
        {
            var volume = new VoxelVolume(sizeX, sizeY, sizeZ);
            volume.Fill(volume.Bounds, material);
            return new ModelDefinition("model." + name, 10, volume, Array.Empty<ModelSpace>());
        }

        private static VoxelMaterial Material(byte id, string key, byte density, byte hardness, ContrabandClass contraband = ContrabandClass.None) =>
            new VoxelMaterial(id, key, default, default, default, 0, 0, 0, density, 0, hardness, "none", contraband);
    }
}
