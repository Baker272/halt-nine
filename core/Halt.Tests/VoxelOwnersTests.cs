#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Desk.Cases;
using Halt.Core.Randomness;
using Halt.Core.Rules;
using Halt.Core.Serialization;
using Halt.Core.Voxels;
using Halt.Core.World;
using Xunit;

namespace Halt.Tests
{
    public class VoxelOwnersTests
    {
        private const byte Wall = 1;

        private static GameRules Rules => RealContent.Rules;

        [Fact]
        public void A_thing_in_the_hollow_of_another_keeps_its_own_voxels()
        {
            VoxelVolume bag = Block(12, Wall);
            bag.Fill(new VoxelBox(1, 1, 1, 11, 11, 11), VoxelVolume.Air);
            VoxelVolume jar = Block(6, 2);
            jar.Fill(new VoxelBox(1, 1, 1, 5, 5, 5), VoxelVolume.Air);
            VoxelVolume ring = Block(2, 2);
            var owners = new VoxelOwners(bag);
            owners.Place(bag, jar, 3, 3, 3, owner: 0);
            owners.Place(bag, ring, 5, 5, 5, owner: 1);

            // Both are of the same material, so only the owner can tell them apart.
            Assert.Equal(0, owners.OwnerOf(bag, 3, 3, 3));
            Assert.Equal(1, owners.OwnerOf(bag, 5, 5, 5));
            Assert.Equal(VoxelOwners.Nobody, owners.OwnerOf(bag, 4, 4, 4));
            Assert.Equal(VoxelOwners.Nobody, owners.OwnerOf(bag, 0, 0, 0));
            Assert.Equal(VoxelOwners.Nobody, owners.OwnerOf(bag, -1, 0, 0));

            var jarBox = new VoxelBox(3, 3, 3, 9, 9, 9);
            Assert.Equal((6 * 6 * 6) - (4 * 4 * 4), owners.Count(bag, jarBox, 0));
            Assert.Equal(8, owners.Count(bag, jarBox, 1));
            Assert.Equal(0, owners.Count(bag, bag.Bounds, 2));
            Assert.Equal(0, owners.Count(bag, bag.Bounds, VoxelOwners.Nobody));
        }

        [Fact]
        public void Two_things_cannot_be_in_the_same_place()
        {
            VoxelVolume bag = Block(8, Wall);
            var owners = new VoxelOwners(bag);
            owners.Place(bag, Block(3, 2), 1, 1, 1, owner: 0);
            VoxelVolume before = bag.Clone();

            Assert.Throws<ArgumentException>(() => owners.Place(bag, Block(3, 3), 3, 3, 3, owner: 1));
            Assert.Throws<ArgumentException>(() => owners.Place(bag, Block(3, 3), 6, 0, 0, owner: 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => owners.Place(bag, Block(1, 3), 5, 5, 5, VoxelOwners.MostThings));
            Assert.Throws<ArgumentOutOfRangeException>(() => owners.Place(bag, Block(1, 3), 5, 5, 5, VoxelOwners.Nobody));
            Assert.Throws<ArgumentException>(() => owners.OwnerOf(Block(9, Wall), 0, 0, 0));
            Assert.Equal(before, bag);
            Assert.Equal(27, owners.Count(bag, bag.Bounds, 0));
            Assert.Equal(0, owners.Count(bag, bag.Bounds, 1));

            owners.Place(bag, Block(1, 3), 5, 5, 5, VoxelOwners.MostThings - 1);
            Assert.Equal(VoxelOwners.MostThings - 1, owners.OwnerOf(bag, 5, 5, 5));
        }

        /// <summary>Every thing has a material of its own here, so the voxels themselves say who is right.</summary>
        [Fact]
        public void Owners_stay_right_through_any_cuts()
        {
            const int Things = 4;
            byte[] ids = { 2, 3, 4, 5 };
            var materials = new MaterialTable(ids.Append(Wall).Select(id => new VoxelMaterial(
                id, "test" + id, default, default, default, 0, 0, 0, 1, 0, 20, "none", ContrabandClass.None)));
            int taken = 0;
            for (ulong seed = 0; seed < 20; seed++)
            {
                RandomStream random = RandomStream.Create(seed, 1);
                VoxelVolume bag = Block(40, Wall);
                bag.Fill(new VoxelBox(2, 2, 2, 38, 38, 38), VoxelVolume.Air);
                var owners = new VoxelOwners(bag);
                for (int thing = 0; thing < Things; thing++)
                {
                    // One in each corner of the bag, so that they never touch.
                    VoxelVolume lump = Block(random.Range(3, 17), ids[thing]);
                    lump.Fill(new VoxelBox(1, 1, 0, 2, 2, lump.SizeZ), VoxelVolume.Air);
                    owners.Place(bag, lump, 3 + (18 * (thing % 2)), 3 + (18 * (thing / 2)), random.Range(3, 20), thing);
                }

                for (int cut = 0; cut < 8; cut++)
                {
                    VoxelVolume before = bag.Clone();
                    VoxelBox removed = Cutter.Cut(bag, materials, (FaceDirection)random.Range(0, 6), random.Range(0, 40), random.Range(0, 40));
                    for (int thing = 0; thing < Things; thing++)
                    {
                        int lost = CountOf(before, ids[thing]) - CountOf(bag, ids[thing]);
                        Assert.Equal(lost, owners.Count(before, removed, thing));
                        Assert.Equal(CountOf(bag, ids[thing]), owners.Count(bag, bag.Bounds, thing));
                        taken += lost;
                    }
                }

                foreach ((int x, int y, int z) in Places(bag.Bounds))
                {
                    int thing = Array.IndexOf(ids, bag[x, y, z]);
                    Assert.Equal(thing, owners.OwnerOf(bag, x, y, z));
                }
            }

            Assert.True(taken > 0, "No cut hit a thing.");
        }

        /// <summary>Nothing about owners is in the save, so the saved record and cuts have to be enough.</summary>
        [Fact]
        public void A_saved_bag_gives_the_same_owners_again()
        {
            const int Cuts = 2;
            int damaged = 0;
            for (int stream = 0; stream < 40; stream++)
            {
                var rulebook = RulebookWriter.Write(1, new Rolls((ulong)stream), Rules);
                BagRecord record = CaseBuilder.Build(
                    PassengerType.Smuggler, new NameList(new Rolls((ulong)stream), Rules.World.People).Of(1), DayTheme.Ordinary, rulebook, RandomStream.Create((ulong)stream, 7), Rules).ToRecord(1).Bag;
                (VoxelVolume bag, VoxelOwners owners) = Pack(record);
                Assert.Equal(new BagContents(record, Rules).Whole, bag);
                for (int item = 0; item < record.Items.Count; item++)
                {
                    int all = Rules.Turned(record.Items[item]).Volume.CountSolid();
                    Assert.Equal(all, owners.Count(bag, bag.Bounds, item));
                }

                // Two cuts from the front, straight at the thing that was packed last.
                var writer = new StateWriter();
                record.Write(writer);
                PackedItem last = record.Items[record.Items.Count - 1];
                VoxelVolume shape = Rules.Turned(last).Volume;
                for (int cut = 0; cut < Cuts; cut++)
                {
                    (int u, int v) = (last.X + (shape.SizeX / 2), last.Y + (shape.SizeY / 2));
                    VoxelBox removed = Cutter.Cut(bag, Rules.Materials, FaceDirection.Toward, u, v);
                    new BagCut(FaceDirection.Toward, u, v, removed).Write(writer);
                }

                var reader = new StateReader(writer.ToArray());
                (VoxelVolume loaded, VoxelOwners again) = Pack(BagRecord.Read(reader));
                for (int cut = 0; cut < Cuts; cut++)
                {
                    loaded.Fill(BagCut.Read(reader).Removed, VoxelVolume.Air);
                }

                reader.ExpectEnd();
                Assert.Equal(bag, loaded);
                Assert.DoesNotContain(Places(bag.Bounds), at => owners.OwnerOf(bag, at.X, at.Y, at.Z) != again.OwnerOf(loaded, at.X, at.Y, at.Z));
                damaged += owners.Count(bag, bag.Bounds, record.Items.Count - 1) < shape.CountSolid() ? 1 : 0;
            }

            Assert.True(damaged > 0, "No cut took anything out of a thing.");
        }

        private static (VoxelVolume Bag, VoxelOwners Owners) Pack(BagRecord record)
        {
            VoxelVolume bag = Rules.EmptyBag(record.ModelId).Volume.Clone();
            foreach (FoldedCloth piece in record.Clothes)
            {
                piece.PlaceInto(bag, Rules);
            }

            var owners = new VoxelOwners(bag);
            for (int i = 0; i < record.Items.Count; i++)
            {
                PackedItem item = record.Items[i];
                owners.Place(bag, Rules.Turned(item).Volume, item.X, item.Y, item.Z, i);
            }

            return (bag, owners);
        }

        private static VoxelVolume Block(int side, byte material)
        {
            var block = new VoxelVolume(side, side, side);
            block.Fill(block.Bounds, material);
            return block;
        }

        private static int CountOf(VoxelVolume volume, byte material)
        {
            int count = 0;
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    foreach (byte voxel in volume.Row(y, z))
                    {
                        count += voxel == material ? 1 : 0;
                    }
                }
            }

            return count;
        }

        private static IEnumerable<(int X, int Y, int Z)> Places(VoxelBox box) =>
            from z in Enumerable.Range(box.LowZ, box.HighZ - box.LowZ)
            from y in Enumerable.Range(box.LowY, box.HighY - box.LowY)
            from x in Enumerable.Range(box.LowX, box.HighX - box.LowX)
            select (x, y, z);
    }
}
