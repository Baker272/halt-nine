#nullable enable
using System;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Randomness;
using Halt.Core.Voxels;
using Xunit;

namespace Halt.Tests
{
    public class CutterTests
    {
        private const byte Soft = 1;
        private const byte Hard = 2;

        private static readonly MaterialTable Materials = new MaterialTable(new[] { Material(Soft, 10), Material(Hard, 255) });

        public static TheoryData<FaceDirection> Faces()
        {
            var faces = new TheoryData<FaceDirection>();
            foreach (FaceDirection face in Enum.GetValues<FaceDirection>())
            {
                faces.Add(face);
            }

            return faces;
        }

        [Theory]
        [MemberData(nameof(Faces))]
        public void A_cut_opens_the_wall_on_its_own_side_and_nothing_else(FaceDirection face)
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 3);
            VoxelVolume before = bag.Clone();
            VoxelBox removed = Cutter.Cut(bag, Materials, face, 14, 15);

            // Written out by hand for each side, so that a mistake in FaceFrame cannot hide here.
            VoxelBox expected = face switch
            {
                FaceDirection.Right => new VoxelBox(37, 7, 6, 40, 23, 22),
                FaceDirection.Left => new VoxelBox(0, 7, 6, 3, 23, 22),
                FaceDirection.Up => new VoxelBox(6, 33, 7, 22, 36, 23),
                FaceDirection.Down => new VoxelBox(6, 0, 7, 22, 3, 23),
                FaceDirection.Away => new VoxelBox(6, 7, 29, 22, 23, 32),
                _ => new VoxelBox(6, 7, 0, 22, 23, 3),
            };
            Assert.Equal(expected, removed);
            Assert.Equal(0, bag.CountSolid(removed));
            Assert.Equal(before.CountSolid() - (16 * 16 * 3), bag.CountSolid());
        }

        [Fact]
        public void The_stored_box_repeats_the_cut()
        {
            for (ulong seed = 0; seed < 200; seed++)
            {
                RandomStream random = RandomStream.Create(seed, 1);
                VoxelVolume bag = Shell(40, 36, 32, wall: random.Range(1, 6));
                bag.Fill(new VoxelBox(8, 8, 8, random.Range(9, 40), random.Range(9, 36), random.Range(9, 32)), Hard);
                VoxelVolume repeated = bag.Clone();
                VoxelVolume again = bag.Clone();
                var face = (FaceDirection)random.Range(0, 6);
                var frame = new FaceFrame(bag, face);
                int u = random.Range(0, frame.SizeU);
                int v = random.Range(0, frame.SizeV);

                VoxelBox found = Cutter.Find(bag, Materials, face, u, v);
                Assert.True(bag.Equals(again), "Looking must not cut.");
                Assert.Equal(found, Cutter.Cut(bag, Materials, face, u, v));
                Assert.Equal(found, Cutter.Cut(again, Materials, face, u, v));
                repeated.Fill(found, VoxelVolume.Air);
                Assert.True(bag.Equals(repeated));
                Assert.True(bag.Equals(again));
            }
        }

        [Fact]
        public void Near_an_edge_the_hole_moves_over()
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 2);
            Assert.Equal(new VoxelBox(0, 0, 0, 16, 16, 2), Cutter.Find(bag, Materials, FaceDirection.Toward, 0, 3));
            Assert.Equal(new VoxelBox(24, 20, 0, 40, 36, 2), Cutter.Find(bag, Materials, FaceDirection.Toward, 39, 35));
        }

        [Fact]
        public void A_side_smaller_than_the_hole_is_cut_whole()
        {
            var slab = new VoxelVolume(5, 20, 4);
            slab.Fill(slab.Bounds, Soft);
            Assert.Equal(new VoxelBox(0, 4, 0, 5, 20, 4), Cutter.Find(slab, Materials, FaceDirection.Toward, 2, 18));
        }

        [Fact]
        public void An_item_against_the_wall_is_not_cut_with_it()
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 2);
            var item = new VoxelBox(8, 8, 2, 22, 22, 8);
            bag.Fill(item, Soft);
            int whole = bag.CountSolid(item);
            VoxelBox removed = Cutter.Cut(bag, Materials, FaceDirection.Toward, 15, 15);
            Assert.Equal(2, removed.HighZ);
            Assert.Equal(whole, bag.CountSolid(item));
        }

        [Fact]
        public void A_second_cut_in_the_same_hole_goes_deeper()
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 2);
            bag.Fill(new VoxelBox(10, 10, 9, 20, 20, 14), Soft);
            Cutter.Cut(bag, Materials, FaceDirection.Toward, 15, 15);
            Assert.Equal(new VoxelBox(7, 7, 9, 23, 23, 14), Cutter.Cut(bag, Materials, FaceDirection.Toward, 15, 15));
        }

        [Fact]
        public void Hard_material_stops_the_cut()
        {
            var block = new VoxelVolume(16, 16, 40);
            block.Fill(block.Bounds, Soft);
            Assert.Equal(Cutter.Strength / (16 * 16 * 10), Cutter.Find(block, Materials, FaceDirection.Toward, 8, 8).HighZ);

            // The hardest material there can be still loses one layer, so a cut is never wasted.
            block.Fill(block.Bounds, Hard);
            Assert.Equal(1, Cutter.Find(block, Materials, FaceDirection.Toward, 8, 8).HighZ);
        }

        [Fact]
        public void Nothing_in_the_way_gives_an_empty_box()
        {
            var volume = new VoxelVolume(20, 20, 20);
            volume[19, 19, 10] = Soft;
            Assert.True(Cutter.Cut(volume, Materials, FaceDirection.Toward, 2, 2).IsEmpty);
            Assert.Equal(1, volume.CountSolid());
        }

        [Fact]
        public void Places_off_the_side_are_refused()
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 2);
            Assert.Throws<ArgumentOutOfRangeException>(() => Cutter.Find(bag, Materials, FaceDirection.Toward, 40, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cutter.Find(bag, Materials, FaceDirection.Right, 32, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cutter.Find(bag, Materials, FaceDirection.Up, 0, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Cutter.Find(bag, Materials, (FaceDirection)6, 0, 0));
        }

        [Fact]
        public void Every_place_on_the_suitcase_can_be_cut_and_the_front_always_opens()
        {
            var rules = ContentLoader.Load(ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content"))).Rules;
            ModelDefinition model = rules.Models.Single(m => m.Id == "model.suitcase_oxblood");
            VoxelBox hiding = model.Spaces.Single(space => space.Name == "double_front").Box;
            foreach (FaceDirection face in Enum.GetValues<FaceDirection>())
            {
                var frame = new FaceFrame(model.Volume, face);
                for (int v = 0; v < frame.SizeV; v += 4)
                {
                    for (int u = 0; u < frame.SizeU; u += 4)
                    {
                        VoxelBox box = Cutter.Find(model.Volume, rules.Materials, face, u, v);
                        Assert.False(box.IsEmpty);
                        bool isOnHidingPlace = u >= hiding.LowX && u < hiding.HighX && v >= hiding.LowY && v < hiding.HighY;
                        if (face == FaceDirection.Toward && isOnHidingPlace)
                        {
                            Assert.Equal(hiding.LowZ, box.HighZ);
                        }
                    }
                }
            }
        }

        [Fact]
        public void A_view_shows_the_first_thing_in_the_way()
        {
            VoxelVolume volume = Scattered(11, 9, 7, seed: 4);
            foreach (FaceDirection face in Enum.GetValues<FaceDirection>())
            {
                var view = new SurfaceView(volume, face);
                for (int v = 0; v < view.SizeV; v++)
                {
                    for (int u = 0; u < view.SizeU; u++)
                    {
                        byte[] ray = Ray(volume, face, u, v);
                        int first = Array.FindIndex(ray, voxel => voxel != VoxelVolume.Air);
                        Assert.Equal(first < 0 ? ray.Length : first, view.Depth(u, v));
                        Assert.Equal(first < 0 ? VoxelVolume.Air : ray[first], view.Material(u, v));
                    }
                }

                Assert.Throws<ArgumentOutOfRangeException>(() => view.Depth(view.SizeU, 0));
            }
        }

        [Fact]
        public void Cutting_lets_the_view_reach_what_was_hidden()
        {
            VoxelVolume bag = Shell(40, 36, 32, wall: 2);
            bag.Fill(new VoxelBox(10, 10, 9, 20, 20, 14), Hard);
            Assert.Equal(Soft, new SurfaceView(bag, FaceDirection.Toward).Material(15, 15));
            Cutter.Cut(bag, Materials, FaceDirection.Toward, 15, 15);
            var view = new SurfaceView(bag, FaceDirection.Toward);
            Assert.Equal((Hard, 9), (view.Material(15, 15), view.Depth(15, 15)));
            Assert.Equal((Soft, 0), (view.Material(30, 15), view.Depth(30, 15)));
        }

        /// <summary>The voxels along one ray, read straight from the volume without FaceFrame.</summary>
        private static byte[] Ray(VoxelVolume volume, FaceDirection face, int u, int v) => face switch
        {
            FaceDirection.Right => Enumerable.Range(0, volume.SizeX).Select(x => volume[x, v, u]).Reverse().ToArray(),
            FaceDirection.Left => Enumerable.Range(0, volume.SizeX).Select(x => volume[x, v, u]).ToArray(),
            FaceDirection.Up => Enumerable.Range(0, volume.SizeY).Select(y => volume[u, y, v]).Reverse().ToArray(),
            FaceDirection.Down => Enumerable.Range(0, volume.SizeY).Select(y => volume[u, y, v]).ToArray(),
            FaceDirection.Away => Enumerable.Range(0, volume.SizeZ).Select(z => volume[u, v, z]).Reverse().ToArray(),
            _ => Enumerable.Range(0, volume.SizeZ).Select(z => volume[u, v, z]).ToArray(),
        };

        private static VoxelVolume Shell(int x, int y, int z, int wall)
        {
            var volume = new VoxelVolume(x, y, z);
            volume.Fill(volume.Bounds, Soft);
            volume.Fill(new VoxelBox(wall, wall, wall, x - wall, y - wall, z - wall), VoxelVolume.Air);
            return volume;
        }

        private static VoxelVolume Scattered(int sizeX, int sizeY, int sizeZ, ulong seed)
        {
            RandomStream random = RandomStream.Create(seed, 1);
            var volume = new VoxelVolume(sizeX, sizeY, sizeZ);
            for (int z = 0; z < sizeZ; z++)
            {
                for (int y = 0; y < sizeY; y++)
                {
                    for (int x = 0; x < sizeX; x++)
                    {
                        volume[x, y, z] = (byte)Math.Max(0, random.Range(-6, 3));
                    }
                }
            }

            return volume;
        }

        private static VoxelMaterial Material(byte id, byte hardness) => new VoxelMaterial(
            id, "test" + id, default, default, default, 0, 0, 0, 1, 0, hardness, "none", ContrabandClass.None);
    }
}
