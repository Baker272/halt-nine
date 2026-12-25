#nullable enable
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using NUnit.Framework;
using UnityEngine;

namespace HaltNine.Voxel.Tests
{
    /// <summary>The fast mesher must draw exactly what the plain one says.</summary>
    public sealed class VoxelSurfaceTests
    {
        private const float Metres = 0.005f;

        private GameContent _content = null!;
        private VoxelPalette _palette = null!;

        [OneTimeSetUp]
        public void LoadContent()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "content"));
            _content = ContentLoader.Load(ContentPack.ReadFolder(folder));
            _palette = new VoxelPalette(_content.Rules.Materials);
        }

        [OneTimeTearDown]
        public void Dispose() => _palette.Dispose();

        [Test]
        public void EveryModelLooksAsThePlainMesherSays()
        {
            foreach (ModelDefinition model in _content.Rules.Models)
            {
                var pivot = new Vector3(3f, 0f, 7.5f);
                using var surface = new VoxelSurface(model.Volume, _palette, Metres, pivot);
                AssertSame(surface.Mesh, model.Volume, pivot, model.Id);
            }
        }

        [Test]
        public void ACutBagLooksAsIfItWereMeshedAgainFromNothing()
        {
            VoxelVolume bag = _content.Rules.Models.Single(m => m.Id == "model.suitcase_oxblood").Volume.Clone();
            using var surface = new VoxelSurface(bag, _palette, Metres, Vector3.zero);
            foreach (FaceDirection face in System.Enum.GetValues(typeof(FaceDirection)))
            {
                var frame = new FaceFrame(bag, face);
                for (int i = 1; i <= 3; i++)
                {
                    VoxelBox removed = Cutter.Cut(bag, _content.Rules.Materials, face, frame.SizeU * i / 4, frame.SizeV * i / 4);
                    surface.Rebuild(removed);
                    AssertSame(surface.Mesh, bag, Vector3.zero, face + " cut " + i);
                }
            }
        }

        [Test]
        public void AnEmptiedVolumeDrawsNothingAndCanBeFilledAgain()
        {
            var volume = new VoxelVolume(40, 5, 5);
            volume.Fill(volume.Bounds, 1);
            using var surface = new VoxelSurface(volume, _palette, Metres, Vector3.zero);
            volume.Fill(volume.Bounds, VoxelVolume.Air);
            surface.Rebuild(volume.Bounds);
            Assert.That(surface.Mesh.GetIndexCount(0), Is.Zero);
            volume.Fill(volume.Bounds, 2);
            surface.Rebuild(volume.Bounds);
            AssertSame(surface.Mesh, volume, Vector3.zero, "filled again");
        }

        [TestCase("wood", SurfaceKind.Wood)]
        [TestCase("wool_rose", SurfaceKind.Cloth)]
        [TestCase("brass", SurfaceKind.Metal)]
        [TestCase("flask_glass", SurfaceKind.Plain)]
        [TestCase("skin_umber", SurfaceKind.Plain)]
        [TestCase("skin_sand", SurfaceKind.Plain)]
        [TestCase("skin_deep", SurfaceKind.Plain)]
        [TestCase("scar_tissue", SurfaceKind.Plain)]
        [TestCase("painted_pine", SurfaceKind.Plain)]
        [TestCase("enamel_signal_red", SurfaceKind.Plain)]
        [TestCase("straw", SurfaceKind.Rough)]
        public void MaterialsHaveTheRightPattern(string key, object kind) =>
            Assert.That(VoxelPalette.KindOf(_content.Rules.Materials.ByKey(key)), Is.EqualTo(kind));

        [Test]
        public void ReportsHowLongALargeBagTakes()
        {
            var bag = new VoxelVolume(128, 64, 96);
            bag.Fill(bag.Bounds, 1);
            bag.Fill(new VoxelBox(3, 3, 3, 125, 61, 93), VoxelVolume.Air);
            for (int x = 6; x < 120; x += 9)
            {
                bag.Fill(new VoxelBox(x, 3, 5, x + 6, 40, 80), (byte)(1 + (x % 12)));
            }

            new VoxelSurface(bag, _palette, Metres, Vector3.zero).Dispose();
            var clock = Stopwatch.StartNew();
            using var surface = new VoxelSurface(bag, _palette, Metres, Vector3.zero);
            double whole = clock.Elapsed.TotalMilliseconds;

            var cuts = new List<double>();
            for (int i = 0; i < 20; i++)
            {
                clock.Restart();
                VoxelBox removed = Cutter.Cut(bag, _content.Rules.Materials, FaceDirection.Toward, 10 + (i * 5), 30);
                surface.Rebuild(removed);
                cuts.Add(clock.Elapsed.TotalMilliseconds);
            }

            clock.Restart();
            GreedyMesher.Build(bag);
            double plain = clock.Elapsed.TotalMilliseconds;
            UnityEngine.Debug.Log($"MEASURED in the Editor on this Mac, 128 x 64 x 96: whole bag {whole:0.00} ms, plain mesher alone {plain:0.00} ms, one cut with its mesh: middle {cuts.OrderBy(c => c).ElementAt(10):0.00} ms, slowest {cuts.Max():0.00} ms.");
            Assert.That(cuts.OrderBy(c => c).ElementAt(10), Is.LessThan(8), "A cut has to fit into one frame.");
        }

        /// <summary>How far the corner is from every worn side of its rectangle.</summary>
        private static Color32 ToWorn(VoxelQuad quad, VoxelCorner corner)
        {
            int axis = (int)quad.Direction / 2;
            int axisU = (axis + 1) % 3;
            int axisV = (axis + 2) % 3;
            var corners = new[] { quad.A, quad.B, quad.C, quad.D };
            return new Color32(
                Far(WornSides.LowU, Along(corner, axisU) - corners.Min(c => Along(c, axisU))),
                Far(WornSides.HighU, corners.Max(c => Along(c, axisU)) - Along(corner, axisU)),
                Far(WornSides.LowV, Along(corner, axisV) - corners.Min(c => Along(c, axisV))),
                Far(WornSides.HighV, corners.Max(c => Along(c, axisV)) - Along(corner, axisV)));

            byte Far(WornSides side, int voxels) => (byte)(voxels + ((quad.Worn & side) != 0 ? 0 : VoxelVertex.FarFromWear));
        }

        private static int Along(VoxelCorner corner, int axis) => axis == 0 ? corner.X : axis == 1 ? corner.Y : corner.Z;

        private void AssertSame(Mesh mesh, VoxelVolume volume, Vector3 pivot, string what)
        {
            var grid = new ChunkGrid(volume);
            var quads = new List<VoxelQuad>();
            for (int chunk = 0; chunk < grid.Count; chunk++)
            {
                quads.AddRange(GreedyMesher.Build(volume, grid.BoxOf(chunk)));
            }

            using Mesh.MeshDataArray all = Mesh.AcquireReadOnlyMeshData(mesh);
            var vertices = all[0].GetVertexData<VoxelVertex>();
            Assert.That(mesh.GetIndexCount(0), Is.LessThanOrEqualTo(vertices.Length / 4 * 6), what);
            int drawn = (int)mesh.GetIndexCount(0) / 6 * 4;

            // Chunks have room to spare. What is in it has no size and draws nothing.
            var shown = new List<VoxelVertex>();
            for (int first = 0; first < drawn; first += 4)
            {
                if (vertices[first].Position != vertices[first + 2].Position)
                {
                    shown.AddRange(new[] { vertices[first], vertices[first + 1], vertices[first + 2], vertices[first + 3] });
                }
            }

            Assert.That(shown.Count, Is.EqualTo(quads.Count * 4), what);
            int at = 0;
            foreach (VoxelQuad quad in quads)
            {
                VoxelMaterial material = _content.Rules.Materials[quad.Material];
                foreach (VoxelCorner corner in new[] { quad.A, quad.B, quad.C, quad.D })
                {
                    VoxelVertex vertex = shown[at++];
                    Vector3 place = (vertex.Position / Metres) + pivot;
                    var expected = new Vector3(corner.X, corner.Y, corner.Z);
                    bool right = Vector3.Distance(place, expected) < 0.02f
                        && Mathf.Abs(vertex.Surface.a - (corner.Openness * 85)) <= 1
                        && vertex.Light.r == material.Light.Red && vertex.Light.g == material.Light.Green && vertex.Light.b == material.Light.Blue
                        && vertex.ToWorn.Equals(ToWorn(quad, corner))
                        && vertex.U == Along(corner, ((int)quad.Direction / 2 + 1) % 3)
                        && vertex.V == Along(corner, ((int)quad.Direction / 2 + 2) % 3)
                        && vertex.Depth == Along(corner, (int)quad.Direction / 2)
                        && vertex.Normal == ((int)quad.Direction % 2 == 0 ? 127u : 129u) << ((int)quad.Direction / 2 * 8);
                    if (!right)
                    {
                        Assert.Fail($"{what}: corner {at - 1} is at {place} with surface {vertex.Surface}, expected {expected} with openness {corner.Openness}.");
                    }
                }
            }
        }
    }
}
