#nullable enable
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Voxels;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Meshing;
using NUnit.Framework;
using UnityEngine;

namespace HaltNine.Voxel.Tests
{
    /// <summary>Weight on the desk has to be the weight in the voxels.</summary>
    public sealed class VoxelBodyTests
    {
        private GameContent _content = null!;

        [OneTimeSetUp]
        public void LoadContent()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "content"));
            _content = ContentLoader.Load(ContentPack.ReadFolder(folder));
        }

        [Test]
        public void EveryModelWeighsWhatItsVoxelsWeigh()
        {
            foreach (ModelDefinition model in _content.Rules.Models)
            {
                MassMoment moment = Balance.Of(model.Volume, _content.Rules.Materials);
                var pivot = new Vector3(model.Volume.SizeX / 2f, 0f, 3f);
                var holder = new GameObject(model.Id);
                Rigidbody body = VoxelBody.Add(holder, model.Volume, moment, VoxelBody.MostItemBoxes, model.VoxelMillimetres, pivot, "wood");
                float metres = model.VoxelMillimetres / 1000f;

                // The core rounds down to whole grams.
                long grams = moment.Grams(model.VoxelMillimetres);
                Assert.That(body.mass * 1000f, Is.InRange(grams - 0.1f, Mathf.Max(2.1f, grams + 1.1f)), model.Id);
                Vector3 centre = (body.centerOfMass / metres) + pivot;
                Assert.That(centre.x, Is.EqualTo(moment.MomentX / (2.0 * moment.Mass)).Within(0.01), model.Id);
                Assert.That(centre.y, Is.EqualTo(moment.MomentY / (2.0 * moment.Mass)).Within(0.01), model.Id);
                Assert.That(centre.z, Is.EqualTo(moment.MomentZ / (2.0 * moment.Mass)).Within(0.01), model.Id);
                Assert.That(holder.GetComponents<BoxCollider>().Length, Is.InRange(1, VoxelBody.MostItemBoxes), model.Id);
                Assert.That(holder.GetComponents<MeshCollider>(), Is.Empty);
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void PiecesHoldEveryVoxelOfTheCutOnce()
        {
            VoxelVolume bag = _content.Rules.Models.Single(m => m.Id == "model.suitcase_oxblood").Volume;
            foreach (FaceDirection side in System.Enum.GetValues(typeof(FaceDirection)))
            {
                var frame = new FaceFrame(bag, side);
                VoxelBox removed = Cutter.Find(bag, _content.Rules.Materials, side, frame.SizeU / 2, frame.SizeV / 2);
                VoxelVolume taken = bag.CopyOf(removed);
                var pieces = PieceSplitter.Split(taken, 7);
                Assert.That(pieces.Sum(taken.CountSolid), Is.EqualTo(bag.CountSolid(removed)), side.ToString());
                Assert.That(pieces.All(taken.Bounds.Contains), Is.True);
                Assert.That(PieceSplitter.Split(taken, 7), Is.EqualTo(pieces), "The same cut breaks the same way.");
                Assert.That(pieces.Count, Is.InRange(1, 24), side.ToString());
            }
        }

        [Test]
        public void ATapHitsTheRightVoxelOnEverySide()
        {
            VoxelVolume bag = _content.Rules.Models.Single(m => m.Id == "model.suitcase_oxblood").Volume;
            using var palette = new VoxelPalette(_content.Rules.Materials);
            VoxelProp prop = VoxelProp.Create("Bag", bag, 5, new Vector3(20f, 3f, 9f), palette, null!, null);
            prop.transform.SetPositionAndRotation(new Vector3(0.3f, -0.2f, 1f), Quaternion.Euler(20f, 130f, -15f));
            try
            {
                foreach (FaceDirection side in System.Enum.GetValues(typeof(FaceDirection)))
                {
                    var frame = new FaceFrame(bag, side);
                    var view = new SurfaceView(bag, side);
                    for (int u = 3; u < frame.SizeU; u += 7)
                    {
                        for (int v = 2; v < frame.SizeV; v += 5)
                        {
                            VoxelBox column = frame.Box(u, v, 0, u + 1, v + 1, 1);
                            Vector3 outside = new Vector3(column.LowX + 0.5f, column.LowY + 0.5f, column.LowZ + 0.5f);
                            var inward = Vector3.zero;
                            inward[(int)side / 2] = (int)side % 2 == 0 ? -1f : 1f;
                            outside -= inward * 30f;
                            Vector3 from = prop.ToScene(outside);
                            var ray = new Ray(from, prop.ToScene(outside + inward) - from);
                            bool found = VoxelTap.TryHit(prop, ray, out Vector3Int voxel, out FaceDirection hitSide);
                            Assert.That(found, Is.EqualTo(view.Material(u, v) != VoxelVolume.Air), $"{side} {u} {v}");
                            if (found)
                            {
                                int depth = view.Depth(u, v);
                                VoxelBox hit = frame.Box(u, v, depth, u + 1, v + 1, depth + 1);
                                Assert.That((hitSide, voxel), Is.EqualTo((side, new Vector3Int(hit.LowX, hit.LowY, hit.LowZ))));
                            }
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(prop.gameObject);
            }
        }
    }
}
