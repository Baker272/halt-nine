#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Randomness;
using Halt.Core.Voxels;
using Xunit;

namespace Halt.Tests
{
    public class BalanceTests
    {
        private static readonly MaterialTable Materials = new MaterialTable(new[] { Material(1, 25), Material(2, 140), Material(3, 255) });

        [Fact]
        public void One_voxel_sits_at_its_middle()
        {
            var volume = new VoxelVolume(8, 8, 8);
            volume[3, 0, 7] = 2;
            AssertSame(new MassMoment(140, 140 * 7, 140 * 1, 140 * 15), Balance.Of(volume, Materials));
        }

        [Fact]
        public void A_weight_at_the_edge_leans_by_hand_worked_grams()
        {
            // A plate 10 voxels wide. 10 x 10 voxels of density 25 and 10 mm stand in the first column:
            // 2,500 x 1,000 / 25,000 = 100 g, with the middle at 5 percent of the width.
            // The left edge carries 95 g and the right edge 5 g.
            var volume = new VoxelVolume(10, 10, 10);
            volume.Fill(new VoxelBox(0, 0, 0, 1, 10, 10), 1);
            MassMoment moment = Balance.Of(volume, Materials);
            Assert.Equal(100, moment.Grams(10));
            Lean lean = Balance.Lean(moment, 10, 10, 10);
            Assert.Equal((-90, 0), (lean.X, lean.Z));

            var atTheBack = new VoxelVolume(10, 10, 10);
            atTheBack.Fill(new VoxelBox(0, 0, 9, 10, 10, 10), 1);
            lean = Balance.Lean(Balance.Of(atTheBack, Materials), 10, 10, 10);
            Assert.Equal((0, 90), (lean.X, lean.Z));
        }

        [Fact]
        public void A_mirrored_volume_leans_the_other_way_and_a_symmetric_one_does_not_lean()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                VoxelVolume volume = Scattered(11, 6, 8, seed);
                var mirrored = new VoxelVolume(11, 6, 8);
                var both = new VoxelVolume(22, 6, 16);
                ForEach(volume, (x, y, z) =>
                {
                    byte voxel = volume[x, y, z];
                    mirrored[10 - x, y, 7 - z] = voxel;
                    both[x, y, z] = both[21 - x, y, z] = both[x, y, 15 - z] = both[21 - x, y, 15 - z] = voxel;
                });

                Lean lean = Balance.Lean(Balance.Of(volume, Materials), 11, 8, 25);
                Lean opposite = Balance.Lean(Balance.Of(mirrored, Materials), 11, 8, 25);
                Assert.NotEqual(0, lean.X);
                Assert.Equal((-lean.X, -lean.Z), (opposite.X, opposite.Z));
                Lean none = Balance.Lean(Balance.Of(both, Materials), 22, 16, 25);
                Assert.Equal((0, 0), (none.X, none.Z));
            }
        }

        [Fact]
        public void Parts_that_are_moved_and_added_equal_the_whole()
        {
            for (ulong seed = 0; seed < 50; seed++)
            {
                VoxelVolume first = Scattered(9, 7, 5, seed);
                VoxelVolume second = Scattered(6, 4, 8, seed + 100);
                var whole = new VoxelVolume(30, 20, 25);
                whole.Place(first, 2, 13, 0);
                whole.Place(second, 24, 0, 17);
                MassMoment added = Balance.Of(first, Materials).Moved(2, 13, 0).Plus(Balance.Of(second, Materials).Moved(24, 0, 17));
                AssertSame(Balance.Of(whole, Materials), added);
                AssertSame(Balance.Of(first, Materials), Balance.Of(first, Materials).Moved(-5, 3, -1).Moved(5, -3, 1));
            }
        }

        [Fact]
        public void Boxes_that_fill_a_volume_add_up_to_it()
        {
            VoxelVolume volume = Scattered(20, 15, 10, seed: 6);
            MassMoment low = Balance.Of(volume, Materials, new VoxelBox(0, 0, 0, 7, 15, 10));
            MassMoment high = Balance.Of(volume, Materials, new VoxelBox(7, 0, 0, 99, 15, 10));
            AssertSame(Balance.Of(volume, Materials), low.Plus(high));
            AssertSame(default, Balance.Of(volume, Materials, new VoxelBox(20, 0, 0, 25, 15, 10)));
        }

        [Fact]
        public void An_empty_volume_is_level_and_weighs_nothing()
        {
            MassMoment moment = Balance.Of(new VoxelVolume(4, 5, 6), Materials);
            Lean lean = Balance.Lean(moment, 4, 6, 5);
            Assert.Equal((0, 0, 0), (moment.Grams(5), lean.X, lean.Z));
            Assert.Throws<ArgumentOutOfRangeException>(() => Balance.Lean(moment, 0, 6, 5));
        }

        [Fact]
        public void The_largest_and_densest_volume_does_not_overflow()
        {
            // All of it in the far half, so that the lean is as large as the numbers can get.
            const int Side = VoxelVolume.MaxSide;
            var volume = new VoxelVolume(Side, Side, Side);
            volume.Fill(volume.Bounds, 3);
            const long Mass = 255L * Side * Side * Side;
            MassMoment full = Balance.Of(volume, Materials);
            AssertSame(new MassMoment(Mass, Mass * Side, Mass * Side, Mass * Side), full);
            Assert.Equal(Mass * 1_000_000 / 25_000, full.Grams(100));

            volume.Fill(new VoxelBox(0, 0, 0, Side / 2, Side, Side), VoxelVolume.Air);
            Lean lean = Balance.Lean(Balance.Of(volume, Materials), Side, Side, 100);
            Assert.Equal((Mass / 2 / 2 * 40, 0), (lean.X, lean.Z));
        }

        [Fact]
        public void An_unknown_material_is_an_error()
        {
            var volume = new VoxelVolume(2, 2, 2);
            volume[1, 1, 1] = 77;
            Assert.Throws<KeyNotFoundException>(() => Balance.Of(volume, Materials));
        }

        private static void AssertSame(MassMoment expected, MassMoment actual) => Assert.Equal(
            (expected.Mass, expected.MomentX, expected.MomentY, expected.MomentZ),
            (actual.Mass, actual.MomentX, actual.MomentY, actual.MomentZ));

        private static VoxelVolume Scattered(int sizeX, int sizeY, int sizeZ, ulong seed)
        {
            RandomStream random = RandomStream.Create(seed, 1);
            var volume = new VoxelVolume(sizeX, sizeY, sizeZ);
            ForEach(volume, (x, y, z) => volume[x, y, z] = (byte)Math.Max(0, random.Range(-2, 4)));
            return volume;
        }

        private static void ForEach(VoxelVolume volume, Action<int, int, int> visit)
        {
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    for (int x = 0; x < volume.SizeX; x++)
                    {
                        visit(x, y, z);
                    }
                }
            }
        }

        private static VoxelMaterial Material(byte id, byte density) => new VoxelMaterial(
            id, "test" + id, default, default, default, 0, 0, 0, density, 0, 60, "none", ContrabandClass.None);
    }
}
