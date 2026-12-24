#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Halt.Core.Voxels;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>Cutting a bag open on the desk, and what the pieces do afterwards.</summary>
    public sealed class PieceTests
    {
        private TestDesk _desk = null!;
        private StepLoop _steps = null!;
        private VoxelProp _bag = null!;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            for (IEnumerator clearing = TestDesk.ClearScene(); clearing.MoveNext();)
            {
                yield return clearing.Current;
            }

            _desk = new TestDesk(QualityPreset.Mac);
            _steps = _desk.Root.gameObject.AddComponent<StepLoop>();
            var top = new GameObject("Desk Top") { layer = StageLayers.Desk };
            top.transform.SetParent(_desk.Root, false);
            var shape = top.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, -0.14f, 0f);
            shape.size = new Vector3(1.2f, 0.28f, 0.6f);
            shape.sharedMaterial = SurfaceFeel.Of("wood");
            _bag = PutBag(0f);
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            _desk.Dispose();
        }

        [UnityTest]
        public IEnumerator NothingStepsWhileTheDeskIsStill()
        {
            PiecePool pool = PoolOf(48);
            _steps.SettleNow();
            int before = _steps.StepsTaken;
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }

            Assert.That(_steps.StepsTaken, Is.EqualTo(before), "A still desk may not cost a step.");

            CutFront(pool, 48, 40, 1);
            yield return null;
            yield return null;
            Assert.That(_steps.StepsTaken, Is.GreaterThan(before));
            int frames = 0;
            while (_steps.IsAnythingAwake && frames++ < 420)
            {
                yield return null;
            }

            Assert.That(_steps.IsAnythingAwake, Is.False, "Everything has to come to rest.");
            before = _steps.StepsTaken;
            yield return null;
            yield return null;
            Assert.That(_steps.StepsTaken, Is.EqualTo(before));
            UnityEngine.Debug.Log($"MEASURED pieces were still after {frames} frames of 1/60 s.");
        }

        [UnityTest]
        public IEnumerator PiecesLandOnTheDeskAndLeaveAHole()
        {
            PiecePool pool = PoolOf(48);
            int solid = _bag.Volume.CountSolid();
            VoxelBox removed = CutFront(pool, 48, 40, 3);
            Assert.That(_bag.Volume.CountSolid(removed), Is.Zero);
            Assert.That(_bag.Volume.CountSolid(), Is.LessThan(solid));
            float grams = pool.InUse.Sum(p => p.Body.mass) * 1000f;
            Assert.That(grams, Is.GreaterThan(20f));
            _steps.SettleNow();
            yield return null;
            foreach (Piece piece in pool.InUse.Where(p => Mathf.Abs(p.transform.position.x) < 0.6f && p.transform.position.y > -0.05f))
            {
                Assert.That(piece.transform.position.y, Is.InRange(0f, 0.35f), "A piece sank into the desk.");
            }

            Assert.That(pool.InUse.Count(p => p.transform.position.y > 0f), Is.GreaterThan(pool.InUse.Count() / 2));
        }

        [UnityTest]
        public IEnumerator MovementIsSmoothBetweenSteps()
        {
            PiecePool pool = PoolOf(48);
            Time.captureDeltaTime = 1f / 120f;
            CutFront(pool, 48, 40, 5);
            yield return null;
            yield return null;
            Transform piece = pool.InUse.First().transform;
            var moves = new List<float>();
            Vector3 last = piece.position;
            for (int i = 0; i < 16; i++)
            {
                yield return null;
                moves.Add((piece.position - last).magnitude * 1000f);
                last = piece.position;
            }

            string all = string.Join(" ", moves.Select(m => m.ToString("0.00")));
            UnityEngine.Debug.Log("MEASURED move per frame at 120 Hz in mm: " + all);
            Assert.That(moves.Count(m => m < 0.01f), Is.Zero, "The picture stands still on every other frame: " + all);
        }

        [UnityTest]
        public IEnumerator ReportsWhatACutCosts()
        {
            PiecePool pool = PoolOf(48);
            Time.captureDeltaTime = 0f;
            var cuts = new List<double>();
            var clock = new Stopwatch();
            for (int i = 0; i < 6; i++)
            {
                clock.Restart();
                CutFront(pool, 14 + (i * 14), 40, i);
                cuts.Add(clock.Elapsed.TotalMilliseconds);
                yield return null;
            }

            var steps = new List<double>();
            for (int i = 0; i < 30; i++)
            {
                clock.Restart();
                Physics.Simulate(StepLoop.Step);
                steps.Add(clock.Elapsed.TotalMilliseconds);
            }

            UnityEngine.Debug.Log($"MEASURED in the Editor on this Mac: cut with mesh and pieces {string.Join(" ", cuts.Select(c => c.ToString("0.0")))} ms. One step with {pool.InUse.Count()} pieces awake: middle {steps.OrderBy(s => s).ElementAt(15):0.00} ms, slowest {steps.Max():0.00} ms.");
        }

        [UnityTest]
        public IEnumerator ShowsACutBag()
        {
            PiecePool pool = PoolOf(48);
            _desk.LookFrom(new Vector3(0.25f, 0.6f, -1.45f), new Vector3(0f, 0.1f, -0.02f));
            _desk.Save("closed", 2504, 2256);
            CutFront(pool, 30, 40, 1);
            for (int frame = 0; frame < 48; frame++)
            {
                if (frame % 2 == 0)
                {
                    _desk.Save($"fall-{frame:00}", 900, 700);
                }

                if (frame == 14)
                {
                    CutFront(pool, 62, 34, 2);
                }

                yield return null;
            }

            _steps.SettleNow();
            yield return null;
            _desk.Save("cut-inner", 2504, 2256);
            _desk.Save("cut-mac", 2560, 1600);
        }

        private VoxelProp PutBag(float turn)
        {
            ModelDefinition model = _desk.Model("suitcase_oxblood");
            VoxelVolume packed = model.Volume.Clone();
            packed.Place(_desk.Model("folded_shirt").Volume, 10, 11, 8);
            packed.Place(_desk.Model("book").Volume, 55, 11, 8);
            var pivot = new Vector3(packed.SizeX / 2f, 0f, packed.SizeZ / 2f);
            VoxelProp bag = VoxelProp.Create("Bag", packed, model.VoxelMillimetres, pivot, _desk.Palette, _desk.Look.VoxelMaterial, _desk.Root);
            bag.gameObject.layer = StageLayers.Bag;
            bag.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.002f, 0.02f), Quaternion.Euler(0f, turn, 0f));
            Rigidbody body = VoxelBody.Add(
                bag.gameObject, model.Volume, Balance.Of(model.Volume, _desk.Content.Rules.Materials), VoxelBody.MostBagBoxes, model.VoxelMillimetres, pivot, "leather");
            _steps.Add(body);
            return bag;
        }

        private PiecePool PoolOf(int most) => PiecePool.Create(most, _desk.Palette, _desk.Look.VoxelMaterial, _steps, _desk.Root);

        private VoxelBox CutFront(PiecePool pool, int u, int v, int cut)
        {
            VoxelBox removed = Cutter.Find(_bag.Volume, _desk.Content.Rules.Materials, FaceDirection.Toward, u, v);
            pool.Cut(_bag, removed, FaceDirection.Toward, cut);
            return removed;
        }
    }
}
