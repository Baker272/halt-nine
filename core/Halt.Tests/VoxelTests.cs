#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Randomness;
using Halt.Core.Serialization;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using Xunit;

namespace Halt.Tests
{
    public class VoxelTests
    {
        [Fact]
        public void Saving_and_loading_gives_the_same_volume()
        {
            VoxelVolume volume = Scattered(13, 7, 21, seed: 3);
            var writer = new StateWriter();
            volume.Write(writer);
            var reader = new StateReader(writer.ToArray());
            Assert.True(volume.Equals(VoxelVolume.Read(reader)));
            reader.ExpectEnd();
        }

        [Fact]
        public void One_changed_voxel_makes_volumes_different()
        {
            VoxelVolume first = Scattered(5, 5, 5, seed: 3);
            VoxelVolume second = Scattered(5, 5, 5, seed: 3);
            Assert.True(first.Equals(second));
            second[4, 4, 4] = 99;
            Assert.False(first.Equals(second));
        }

        [Fact]
        public void Long_runs_and_the_largest_size_survive_saving()
        {
            var volume = new VoxelVolume(256, 1, 256);
            var writer = new StateWriter();
            volume.Write(writer);
            Assert.True(volume.Equals(VoxelVolume.Read(new StateReader(writer.ToArray()))));
        }

        [Fact]
        public void A_vox_file_keeps_up_as_up()
        {
            // Size 2 x 3 x 4 in the file, where the last number is up. One voxel at (1, 2, 3) with id 7.
            VoxelVolume volume = VoxFile.Read(VoxBytes((2, 3, 4), (1, 2, 3, 7)));
            Assert.Equal((2, 4, 3), (volume.SizeX, volume.SizeY, volume.SizeZ));
            Assert.Equal(7, volume[1, 3, 2]);
            Assert.Equal(1, volume.CountSolid());
        }

        [Fact]
        public void Damaged_vox_files_are_refused()
        {
            byte[] good = VoxBytes((2, 3, 4), (1, 2, 3, 7));
            for (int length = 0; length < good.Length; length++)
            {
                Assert.Throws<DataFormatException>(() => VoxFile.Read(good[..length]));
            }

            Assert.Throws<DataFormatException>(() => VoxFile.Read(VoxBytes((2, 3, 4), (2, 0, 0, 7))));
        }

        [Fact]
        public void A_solid_box_needs_six_rectangles()
        {
            VoxelVolume volume = Filled(9, 4, 6);
            List<VoxelQuad> quads = GreedyMesher.Build(volume);
            Assert.Equal(6, quads.Count);
            Assert.All(quads, q => Assert.All(Corners(q), c => Assert.Equal(3, c.Openness)));
        }

        [Fact]
        public void A_step_is_darker_in_its_corner()
        {
            // A floor with one block on it. The floor corner that touches the block loses light.
            var volume = new VoxelVolume(3, 2, 3);
            for (int x = 0; x < 3; x++)
            {
                for (int z = 0; z < 3; z++)
                {
                    volume[x, 0, z] = 1;
                }
            }

            volume[0, 1, 1] = 1;
            VoxelCorner[] floor = GreedyMesher.Build(volume)
                .Where(q => q.Direction == FaceDirection.Up && q.A.Y == 1)
                .SelectMany(Corners)
                .ToArray();
            Assert.Contains(floor, c => c.X == 1 && c.Z == 1 && c.Openness < 3);
            Assert.All(floor.Where(c => c.X == 3), c => Assert.Equal(3, c.Openness));
        }

        [Fact]
        public void The_mesh_covers_every_visible_face_once_and_nothing_else()
        {
            for (ulong seed = 0; seed < 40; seed++)
            {
                VoxelVolume volume = Scattered(9, 7, 8, seed);
                AssertSameSurface(volume, GreedyMesher.Build(volume));
            }
        }

        [Fact]
        public void Triangles_face_outward()
        {
            foreach (VoxelQuad quad in GreedyMesher.Build(Scattered(6, 6, 6, seed: 8)))
            {
                int axis = (int)quad.Direction / 2;
                int sign = (int)quad.Direction % 2 == 0 ? 1 : -1;
                Assert.Equal(sign, Math.Sign(Normal(quad.A, quad.B, quad.C)[axis]));
                Assert.Equal(sign, Math.Sign(Normal(quad.A, quad.C, quad.D)[axis]));
            }
        }

        [Fact]
        public void The_suitcase_model_loads_and_is_hollow()
        {
            IReadOnlyDictionary<string, byte[]> files = ContentPack.ReadFolder(Path.Combine(AppContext.BaseDirectory, "content"));
            ModelDefinition model = ContentLoader.Load(files).Models.Single(m => m.Id == "model.suitcase_oxblood");
            VoxelVolume suitcase = model.Volume;
            Assert.Equal(new[] { "main", "false_bottom", "double_front" }, model.Spaces.Select(space => space.Name));
            foreach (ModelSpace hiding in model.Spaces.Where(space => space.IsHiding))
            {
                Assert.Equal(0, suitcase.CountSolid(hiding.Box));
            }

            Assert.InRange(suitcase.SizeX, 32, 128);
            int inside = suitcase.CountSolid();
            Assert.InRange(inside, 1, suitcase.SizeX * suitcase.SizeY * suitcase.SizeZ * 9 / 10);
            AssertSameSurface(suitcase, GreedyMesher.Build(suitcase));
        }

        private static void AssertSameSurface(VoxelVolume volume, List<VoxelQuad> quads)
        {
            var covered = new Dictionary<(int, int, int, FaceDirection), byte>();
            foreach (VoxelQuad quad in quads)
            {
                VoxelCorner[] corners = Corners(quad).ToArray();
                int axis = (int)quad.Direction / 2;
                bool positive = (int)quad.Direction % 2 == 0;
                int[] low = { corners.Min(c => c.X), corners.Min(c => c.Y), corners.Min(c => c.Z) };
                int[] high = { corners.Max(c => c.X), corners.Max(c => c.Y), corners.Max(c => c.Z) };
                Assert.Equal(low[axis], high[axis]);
                low[axis] -= positive ? 1 : 0;
                high[axis] = low[axis] + 1;
                for (int x = low[0]; x < high[0]; x++)
                {
                    for (int y = low[1]; y < high[1]; y++)
                    {
                        for (int z = low[2]; z < high[2]; z++)
                        {
                            Assert.True(covered.TryAdd((x, y, z, quad.Direction), quad.Material), "A face is covered twice.");
                        }
                    }
                }
            }

            int expected = 0;
            for (int x = 0; x < volume.SizeX; x++)
            {
                for (int y = 0; y < volume.SizeY; y++)
                {
                    for (int z = 0; z < volume.SizeZ; z++)
                    {
                        foreach ((FaceDirection direction, int dx, int dy, int dz) in Neighbours)
                        {
                            if (volume[x, y, z] == VoxelVolume.Air || volume[x + dx, y + dy, z + dz] != VoxelVolume.Air)
                            {
                                continue;
                            }

                            expected++;
                            Assert.True(covered.TryGetValue((x, y, z, direction), out byte material), "A visible face is missing.");
                            Assert.Equal(volume[x, y, z], material);
                        }
                    }
                }
            }

            Assert.Equal(expected, covered.Count);
        }

        private static readonly (FaceDirection, int, int, int)[] Neighbours =
        {
            (FaceDirection.Right, 1, 0, 0), (FaceDirection.Left, -1, 0, 0),
            (FaceDirection.Up, 0, 1, 0), (FaceDirection.Down, 0, -1, 0),
            (FaceDirection.Away, 0, 0, 1), (FaceDirection.Toward, 0, 0, -1),
        };

        private static IEnumerable<VoxelCorner> Corners(VoxelQuad quad) => new[] { quad.A, quad.B, quad.C, quad.D };

        private static int[] Normal(VoxelCorner a, VoxelCorner b, VoxelCorner c)
        {
            int ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z;
            int vx = c.X - a.X, vy = c.Y - a.Y, vz = c.Z - a.Z;
            return new[] { (uy * vz) - (uz * vy), (uz * vx) - (ux * vz), (ux * vy) - (uy * vx) };
        }

        private static VoxelVolume Filled(int x, int y, int z) => Make(x, y, z, () => 1);

        private static VoxelVolume Scattered(int x, int y, int z, ulong seed)
        {
            RandomStream random = RandomStream.Create(seed, 1);
            return Make(x, y, z, () => (byte)Math.Max(0, random.Range(-2, 3)));
        }

        private static VoxelVolume Make(int sizeX, int sizeY, int sizeZ, Func<byte> voxel)
        {
            var volume = new VoxelVolume(sizeX, sizeY, sizeZ);
            for (int z = 0; z < sizeZ; z++)
            {
                for (int y = 0; y < sizeY; y++)
                {
                    for (int x = 0; x < sizeX; x++)
                    {
                        volume[x, y, z] = voxel();
                    }
                }
            }

            return volume;
        }

        private static byte[] Tag(string text) => System.Text.Encoding.ASCII.GetBytes(text);

        private static byte[] VoxBytes((int X, int Y, int Z) size, (byte X, byte Y, byte Z, byte Id) voxel)
        {
            var parts = new StateWriter();
            parts.WriteRaw(Tag("SIZE"));
            parts.WriteInt(12);
            parts.WriteInt(0);
            parts.WriteInt(size.X);
            parts.WriteInt(size.Y);
            parts.WriteInt(size.Z);
            parts.WriteRaw(Tag("XYZI"));
            parts.WriteInt(8);
            parts.WriteInt(0);
            parts.WriteInt(1);
            parts.WriteRaw(new[] { voxel.X, voxel.Y, voxel.Z, voxel.Id });

            var file = new StateWriter();
            file.WriteRaw(Tag("VOX "));
            file.WriteInt(150);
            file.WriteRaw(Tag("MAIN"));
            file.WriteInt(0);
            file.WriteInt(parts.ToArray().Length);
            file.WriteRaw(parts.ToArray());
            return file.ToArray();
        }
    }
}
