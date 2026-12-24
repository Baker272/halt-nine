#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Halt.Core.Voxels;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using HaltNine.Voxel.Meshing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>Cutting a bag open on the desk, and what the pieces do afterwards.</summary>
    public sealed class PieceTests
    {
        private static readonly Vector3 DeskSize = new Vector3(1.2f, 0.28f, 0.24f);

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
            shape.size = DeskSize;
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
            for (int cut = 4; cut < 9; cut++)
            {
                CutFront(pool, 10 + ((cut - 4) * 18), cut % 2 == 0 ? 44 : 22, cut);
                _steps.SettleNow();
                yield return null;
            }

            int all = pool.InUse.Count();
            int onDesk = pool.InUse.Count(p => p.transform.position.y > 0f && p.transform.position.y < 0.35f);
            UnityEngine.Debug.Log($"MEASURED {onDesk} of the last {all} pieces stay on the desk.");
            Assert.That(onDesk, Is.GreaterThanOrEqualTo(all * 0.8f));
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
            for (int i = 1; i < moves.Count; i++)
            {
                Assert.That(moves[i] / moves[i - 1], Is.InRange(0.6f, 1.6f), "The motion is uneven: " + all);
            }
        }

        [UnityTest]
        public IEnumerator PiecesComeBackWhereTheyLay()
        {
            PiecePool pool = PoolOf(48);
            VoxelVolume whole = _bag.Volume;
            VoxelBox removed = CutFront(pool, 48, 40, 4);
            _steps.SettleNow();
            yield return null;
            Dictionary<int, Pose> places = pool.InUse.ToDictionary(p => p.Number, p => new Pose(p.transform.position, p.transform.rotation));
            Dictionary<int, float> masses = pool.InUse.ToDictionary(p => p.Number, p => p.Body.mass);
            pool.Clear();
            Assert.That(pool.InUse, Is.Empty);

            int before = _steps.StepsTaken;
            pool.Lay(_bag, whole.CopyOf(removed), 4, number => places.TryGetValue(number, out Pose pose) ? pose : (Pose?)null);
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }

            Assert.That(pool.InUse.Count(), Is.EqualTo(places.Count));
            foreach (Piece piece in pool.InUse)
            {
                Assert.That(piece.Cut, Is.EqualTo(4));
                Assert.That(Vector3.Distance(piece.transform.position, places[piece.Number].position), Is.LessThan(0.0005f));
                Assert.That(piece.Body.mass, Is.EqualTo(masses[piece.Number]).Within(0.0001f), "It has to be the same piece.");
            }

            Assert.That(_steps.StepsTaken, Is.EqualTo(before), "Pieces that are laid out lie still.");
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
                Physics.Simulate(StepLoop.LongestStep);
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
            for (int frame = 0; frame < 110; frame++)
            {
                if (frame % 2 == 0)
                {
                    _desk.Save($"fall-{frame:000}", 900, 700);
                }

                if (frame == 40)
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
            bag.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.002f, 0.03f), Quaternion.Euler(0f, turn, 0f));
            Rigidbody body = VoxelBody.Add(
                bag.gameObject, model.Volume, Balance.Of(model.Volume, _desk.Content.Rules.Materials), VoxelBody.MostBagBoxes, model.VoxelMillimetres, pivot, "leather");
            _steps.Add(body);
            return bag;
        }

        private PiecePool PoolOf(int most) => PiecePool.Create(most, new Bounds(new Vector3(0f, -0.14f, 0f), DeskSize), _desk.Palette, _desk.Look.VoxelMaterial, _steps, _desk.Root);

        private VoxelBox CutFront(PiecePool pool, int u, int v, int cut)
        {
            VoxelBox removed = Cutter.Find(_bag.Volume, _desk.Content.Rules.Materials, FaceDirection.Toward, u, v);
            VoxelVolume taken = _bag.Volume.CopyOf(removed);
            VoxelVolume after = _bag.Volume.Clone();
            after.Fill(removed, VoxelVolume.Air);
            pool.Throw(_bag, taken, removed, FaceDirection.Toward, cut);
            _bag.Change(after, removed);
            return removed;
        }
    }
}
