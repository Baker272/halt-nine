#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Randomness;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using Xunit;

namespace Halt.Tests
{
    public class ChunkTests
    {
        private const byte Leather = 1;

        private static readonly MaterialTable Materials = new MaterialTable(new[] { Material(Leather, 255), Material(2, 40), Material(3, 90) });

        /// <summary>Looks at the solid neighbours of every voxel face directly, without the mesher.</summary>
        [Fact]
        public void The_mesh_has_the_right_faces_and_shading()
        {
            for (ulong seed = 0; seed < 12; seed++)
            {
                VoxelVolume volume = Scattered(9, 8, 7, seed);
                AssertSame(Expected(volume), Surface(GreedyMesher.Build(volume)));
            }
        }

        [Theory]
        [InlineData(70, 40, 33)]
        [InlineData(32, 64, 32)]
        [InlineData(31, 5, 65)]
        public void All_chunks_together_are_the_whole_mesh(int sizeX, int sizeY, int sizeZ)
        {
            for (ulong seed = 0; seed < 3; seed++)
            {
                VoxelVolume volume = Scattered(sizeX, sizeY, sizeZ, seed);
                var grid = new ChunkGrid(volume);
                IEnumerable<VoxelQuad> chunks = Enumerable.Range(0, grid.Count).SelectMany(chunk => GreedyMesher.Build(volume, grid.BoxOf(chunk)));
                AssertSame(Surface(GreedyMesher.Build(volume)), Surface(chunks));
            }
        }

        [Fact]
        public void Every_voxel_is_in_exactly_one_chunk()
        {
            var volume = new VoxelVolume(70, 40, 33);
            var grid = new ChunkGrid(volume);
            Assert.Equal(3 * 2 * 2, grid.Count);
            for (int chunk = 0; chunk < grid.Count; chunk++)
            {
                VoxelBox box = grid.BoxOf(chunk);
                Assert.Equal(0, volume.CountSolid(box));
                volume.Fill(box, Leather);
            }

            Assert.Equal(70 * 40 * 33, volume.CountSolid());
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.BoxOf(grid.Count));
        }

        [Fact]
        public void After_a_cut_only_the_touched_chunks_need_meshing()
        {
            for (ulong seed = 0; seed < 12; seed++)
            {
                RandomStream random = RandomStream.Create(seed, 2);
                VoxelVolume bag = Bag(80, 50, 40);
                var grid = new ChunkGrid(bag);
                List<VoxelQuad>[] chunks = Enumerable.Range(0, grid.Count).Select(chunk => GreedyMesher.Build(bag, grid.BoxOf(chunk))).ToArray();
                for (int cut = 0; cut < 4; cut++)
                {
                    var frame = new FaceFrame(bag, (FaceDirection)random.Range(0, 6));
                    VoxelBox removed = Cutter.Cut(bag, Materials, frame.Face, random.Range(0, frame.SizeU), random.Range(0, frame.SizeV));
                    List<int> touched = grid.Touching(removed);
                    Assert.InRange(touched.Count, 1, grid.Count - 1);
                    foreach (int chunk in touched)
                    {
                        chunks[chunk] = GreedyMesher.Build(bag, grid.BoxOf(chunk));
                    }

                    AssertSame(Surface(GreedyMesher.Build(bag)), Surface(chunks.SelectMany(quads => quads)));
                }
            }
        }

        [Fact]
        public void A_change_at_the_edge_of_a_chunk_reaches_its_neighbour()
        {
            var grid = new ChunkGrid(new VoxelVolume(96, 64, 64));
            Assert.Equal(new[] { 0 }, grid.Touching(new VoxelBox(4, 4, 4, 31, 31, 31)));
            Assert.Equal(new[] { 0, 1 }, grid.Touching(new VoxelBox(4, 4, 4, 32, 31, 31)));
            Assert.Equal(new[] { 0, 1 }, grid.Touching(new VoxelBox(32, 4, 4, 40, 31, 31)));
            Assert.Equal(new[] { 1 }, grid.Touching(new VoxelBox(33, 4, 4, 40, 31, 31)));
            Assert.Equal(12, grid.Touching(new VoxelBox(0, 0, 0, 96, 64, 64)).Count);
            Assert.Empty(grid.Touching(new VoxelBox(5, 5, 5, 5, 9, 9)));
            Assert.Empty(grid.Touching(new VoxelBox(96, 0, 0, 99, 9, 9)));
        }

        [Fact]
        public void The_plate_holds_the_deepest_and_densest_ray()
        {
            var volume = new VoxelVolume(2, 1, VoxelVolume.MaxSide);
            volume.Fill(new VoxelBox(1, 0, 0, 2, 1, VoxelVolume.MaxSide), Leather);
            var plate = new XRayPlate(volume, Materials);
            Assert.Equal(255 * 256, plate.Density(1, 0, 0, 256));
            Assert.Equal(255, plate.Density(1, 0, 255, 256));
            Assert.Equal(0, plate.Density(0, 0, 0, 256));
        }

        [Fact]
        public void A_voxel_of_no_known_material_is_an_error_everywhere()
        {
            var volume = new VoxelVolume(2, 2, 2);
            volume[1, 1, 1] = 77;
            Assert.Throws<KeyNotFoundException>(() => new XRayPlate(volume, Materials));
            Assert.Throws<KeyNotFoundException>(() => Scale.Grams(volume, 5, Materials));
            Assert.Throws<KeyNotFoundException>(() => Cutter.Find(volume, Materials, FaceDirection.Toward, 0, 0));
        }

        private static void AssertSame(Dictionary<(int, int, int, FaceDirection), int> expected, Dictionary<(int, int, int, FaceDirection), int> actual)
        {
            Assert.Equal(expected.Count, actual.Count);
            foreach (KeyValuePair<(int, int, int, FaceDirection), int> face in expected)
            {
                Assert.True(actual.TryGetValue(face.Key, out int found) && found == face.Value, "A face is missing or looks different.");
            }
        }

        /// <summary>
        /// Every voxel face of a mesh, however it was cut into rectangles, with its material, the
        /// openness of its corners, the diagonal it is split along and its worn sides.
        /// </summary>
        private static Dictionary<(int, int, int, FaceDirection), int> Surface(IEnumerable<VoxelQuad> quads)
        {
            var faces = new Dictionary<(int, int, int, FaceDirection), int>();
            foreach (VoxelQuad quad in quads)
            {
                int axis = (int)quad.Direction / 2;
                int axisU = (axis + 1) % 3;
                int axisV = (axis + 2) % 3;
                int[][] corners = new[] { quad.A, quad.B, quad.C, quad.D }.Select(c => new[] { c.X, c.Y, c.Z, c.Openness }).ToArray();
                int lowU = corners.Min(c => c[axisU]), highU = corners.Max(c => c[axisU]);
                int lowV = corners.Min(c => c[axisV]), highV = corners.Max(c => c[axisV]);
                int At(int u, int v) => corners.Single(c => c[axisU] == u && c[axisV] == v)[3];
                bool lowToHigh = (corners[0][axisU] == lowU) == (corners[0][axisV] == lowV);
                int look = Look(quad.Material, At(lowU, lowV), At(highU, lowV), At(highU, highV), At(lowU, highV), lowToHigh);
                bool Has(WornSides side) => (quad.Worn & side) != 0;

                // A stretched rectangle is only right when the shading stays the same along the stretch.
                Assert.True(highU - lowU == 1 || (At(lowU, lowV) == At(highU, lowV) && At(lowU, highV) == At(highU, highV)));
                Assert.True(highV - lowV == 1 || (At(lowU, lowV) == At(lowU, highV) && At(highU, lowV) == At(highU, highV)));
                var place = new int[3];
                place[axis] = corners[0][axis] - ((int)quad.Direction % 2 == 0 ? 1 : 0);
                for (place[axisV] = lowV; place[axisV] < highV; place[axisV]++)
                {
                    for (place[axisU] = lowU; place[axisU] < highU; place[axisU]++)
                    {
                        int u = place[axisU], v = place[axisV];
                        int worn = Worn(
                            Has(WornSides.LowU) && u == lowU,
                            Has(WornSides.HighU) && u == highU - 1,
                            Has(WornSides.LowV) && v == lowV,
                            Has(WornSides.HighV) && v == highV - 1);
                        Assert.True(faces.TryAdd((place[0], place[1], place[2], quad.Direction), look | worn), "A face is covered twice.");
                    }
                }
            }

            return faces;
        }

        private static Dictionary<(int, int, int, FaceDirection), int> Expected(VoxelVolume volume)
        {
            var faces = new Dictionary<(int, int, int, FaceDirection), int>();
            for (int z = 0; z < volume.SizeZ; z++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    for (int x = 0; x < volume.SizeX; x++)
                    {
                        foreach (FaceDirection direction in Enum.GetValues<FaceDirection>())
                        {
                            int axis = (int)direction / 2;
                            int step = (int)direction % 2 == 0 ? 1 : -1;
                            bool IsSolid(int u, int v, int inFront = 1)
                            {
                                var at = new[] { x, y, z };
                                at[axis] += step * inFront;
                                at[(axis + 1) % 3] += u;
                                at[(axis + 2) % 3] += v;
                                return volume[at[0], at[1], at[2]] != VoxelVolume.Air;
                            }

                            bool IsBend(int u, int v) => !IsSolid(u, v, 0) && !IsSolid(u, v);

                            int Openness(int u, int v)
                            {
                                bool sideU = IsSolid(u, 0), sideV = IsSolid(0, v);
                                return sideU && sideV ? 0 : 3 - new[] { sideU, sideV, IsSolid(u, v) }.Count(solid => solid);
                            }

                            if (volume[x, y, z] != VoxelVolume.Air && !IsSolid(0, 0))
                            {
                                int lowLow = Openness(-1, -1), highLow = Openness(1, -1), highHigh = Openness(1, 1), lowHigh = Openness(-1, 1);
                                faces.Add((x, y, z, direction), Look(
                                    volume[x, y, z], lowLow, highLow, highHigh, lowHigh, lowLow + highHigh >= highLow + lowHigh)
                                    | Worn(IsBend(-1, 0), IsBend(1, 0), IsBend(0, -1), IsBend(0, 1)));
                            }
                        }
                    }
                }
            }

            return faces;
        }

        private static int Look(byte material, int lowLow, int highLow, int highHigh, int lowHigh, bool lowToHigh) =>
            material | (lowLow << 8) | (highLow << 10) | (highHigh << 12) | (lowHigh << 14) | (lowToHigh ? 1 << 16 : 0);

        private static int Worn(bool lowU, bool highU, bool lowV, bool highV) =>
            (lowU ? 1 << 17 : 0) | (highU ? 1 << 18 : 0) | (lowV ? 1 << 19 : 0) | (highV ? 1 << 20 : 0);

        [Fact]
        public void A_plain_block_is_worn_all_around_and_still_only_six_rectangles()
        {
            var block = new VoxelVolume(20, 9, 14);
            block.Fill(block.Bounds, Leather);
            List<VoxelQuad> quads = GreedyMesher.Build(block);
            Assert.Equal(6, quads.Count);
            Assert.All(quads, quad => Assert.Equal(WornSides.LowU | WornSides.HighU | WornSides.LowV | WornSides.HighV, quad.Worn));
        }

        private static VoxelVolume Bag(int x, int y, int z)
        {
            var bag = new VoxelVolume(x, y, z);
            bag.Fill(bag.Bounds, Leather);
            bag.Fill(new VoxelBox(2, 2, 2, x - 2, y - 2, z - 2), VoxelVolume.Air);
            bag.Fill(new VoxelBox(10, 2, 8, 40, 30, 20), 2);
            bag.Fill(new VoxelBox(28, 25, 15, 70, 44, 38), 3);
            return bag;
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
                        volume[x, y, z] = (byte)Math.Max(0, random.Range(-2, 3));
                    }
                }
            }

            return volume;
        }

        private static VoxelMaterial Material(byte id, byte density) => new VoxelMaterial(
            id, "test" + id, default, default, default, 0, 0, 0, density, 0, 60, "none", ContrabandClass.None);
    }
}
