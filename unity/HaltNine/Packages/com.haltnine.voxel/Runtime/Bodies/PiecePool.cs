#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// The pieces that cuts leave behind. They are made of the voxels that were really there, fall,
    /// scatter over the desk and lie still. When all are in use, the oldest is used again.
    /// </summary>
    public sealed class PiecePool : MonoBehaviour
    {
        // A piece that rocks forever would keep the physics running, so it is stopped after this.
        private const float LongestSeconds = 4f;

        // What drops this far below the desk is out of sight.
        private const float LostBelow = 0.5f;

        // How far from the hole pieces come down, outward and to both sides.
        private const float LeastReach = 0.03f;
        private const float MostReach = 0.13f;
        private const float SideReach = 0.16f;

        // Pieces aim this far inside the edge of the desk, because they still slide a little.
        private const float EdgeMargin = 0.045f;

        private readonly List<Piece> _pieces = new List<Piece>();
        private VoxelPalette _palette = null!;
        private StepLoop _steps = null!;
        private Bounds _desk;
        private int _next;

        /// <summary>The pieces that are in the scene, in no special order.</summary>
        public IEnumerable<Piece> InUse
        {
            get
            {
                foreach (Piece piece in _pieces)
                {
                    if (piece.gameObject.activeSelf)
                    {
                        yield return piece;
                    }
                }
            }
        }

        /// <param name="desk">Where pieces should come to rest, in the scene. Its top is the desk top.</param>
        public static PiecePool Create(
            int most, Bounds desk, VoxelPalette palette, Material material, StepLoop steps, Transform? parent)
        {
            var holder = new GameObject("Pieces");
            holder.transform.SetParent(parent, false);
            var pool = holder.AddComponent<PiecePool>();
            pool._palette = palette;
            pool._steps = steps;
            pool._desk = desk;
            for (int i = 0; i < most; i++)
            {
                Piece piece = Piece.Create(holder.transform, material);
                steps.Add(piece.Body);
                pool._pieces.Add(piece);
            }

            return pool;
        }

        /// <summary>Breaks what a cut took out of the prop and throws the pieces onto the desk.</summary>
        /// <param name="taken">The voxels that were there, in a volume as big as the box.</param>
        /// <param name="cut">Which cut of this bag it is. It decides how things break, and names the pieces in a saved desk.</param>
        public void Throw(VoxelProp prop, VoxelVolume taken, VoxelBox removed, FaceDirection side, int cut)
        {
            List<VoxelBox> boxes = PieceSplitter.Split(taken, cut);
            var random = new System.Random(cut);
            Quaternion rotation = prop.transform.rotation;
            Vector3 outward = rotation * Outward(side);

            // Pieces start just outside the hole. Inside it they would stick in the bag's own shape.
            Vector3 clear = outward * ((DepthOf(removed, side) * prop.VoxelMillimetres / 1000f) + 0.004f);
            for (int i = 0; i < boxes.Count; i++)
            {
                Piece piece = Take(prop, taken, boxes[i], cut, i);
                Vector3 start = prop.ToScene(CornerOf(removed) + MiddleOf(boxes[i])) + clear;
                Put(piece, start, rotation);
                piece.Body.linearVelocity = Toss(start, LandingPlace(start, outward, random), Between(random, 0.1f, 0.75f));
                piece.Body.angularVelocity = new Vector3(Between(random, -10f, 10f), Between(random, -10f, 10f), Between(random, -10f, 10f));
                piece.Body.WakeUp();
            }
        }

        /// <summary>Lays the pieces of an earlier cut out again, for a saved desk.</summary>
        /// <param name="place">Gives the resting place of a piece by its number, or null when it is gone.</param>
        public void Lay(VoxelProp prop, VoxelVolume taken, int cut, Func<int, Pose?> place)
        {
            List<VoxelBox> boxes = PieceSplitter.Split(taken, cut);
            for (int i = 0; i < boxes.Count; i++)
            {
                if (place(i) is { } pose)
                {
                    Piece piece = Take(prop, taken, boxes[i], cut, i);
                    Put(piece, pose.position, pose.rotation);
                    piece.Body.Sleep();
                }
            }
        }

        public void Clear()
        {
            foreach (Piece piece in _pieces)
            {
                piece.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            foreach (Piece piece in _pieces)
            {
                if (!piece.gameObject.activeSelf || piece.Body.IsSleeping())
                {
                    continue;
                }

                piece.SecondsAwake += Time.deltaTime;
                if (piece.transform.position.y < _desk.max.y - LostBelow)
                {
                    piece.gameObject.SetActive(false);
                }
                else if (piece.SecondsAwake > LongestSeconds)
                {
                    piece.Body.Sleep();
                }
            }
        }

        private void OnDestroy()
        {
            foreach (Piece piece in _pieces)
            {
                _steps.Remove(piece.Body);
            }
        }

        private Piece Take(VoxelProp prop, VoxelVolume taken, VoxelBox box, int cut, int number)
        {
            Piece piece = _pieces[_next];
            _next = (_next + 1) % _pieces.Count;
            piece.Become(taken.CopyOf(box), prop.VoxelMillimetres, _palette, cut, number);
            return piece;
        }

        private static void Put(Piece piece, Vector3 position, Quaternion rotation)
        {
            piece.transform.SetPositionAndRotation(position, rotation);
            piece.Body.position = position;
            piece.Body.rotation = rotation;
        }

        /// <summary>Somewhere on the desk near the hole, so that pieces gather in front of the bag and stay in reach.</summary>
        private Vector3 LandingPlace(Vector3 start, Vector3 outward, System.Random random)
        {
            Vector3 flat = Vector3.ProjectOnPlane(outward, Vector3.up);
            Vector3 place = start
                + (flat * Between(random, LeastReach, MostReach))
                + (Vector3.Cross(Vector3.up, flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.forward) * Between(random, -SideReach, SideReach));
            return new Vector3(
                Inside(place.x, _desk.min.x, _desk.max.x, random),
                _desk.max.y,
                Inside(place.z, _desk.min.z, _desk.max.z, random));
        }

        /// <summary>Keeps a place off the edge. Places beyond it are spread a little, or they would all land in one line.</summary>
        private static float Inside(float place, float low, float high, System.Random random)
        {
            low += EdgeMargin;
            high -= EdgeMargin;
            return place < low ? low + Between(random, 0f, 0.02f) : place > high ? high - Between(random, 0f, 0.02f) : place;
        }

        /// <summary>The speed that carries a thing from one place to the other, starting with this speed upward.</summary>
        private static Vector3 Toss(Vector3 start, Vector3 target, float up)
        {
            float gravity = -Physics.gravity.y;
            float drop = Mathf.Max(0f, start.y - target.y);
            float seconds = (up + Mathf.Sqrt((up * up) + (2f * gravity * drop))) / gravity;
            Vector3 speed = (target - start) / Mathf.Max(seconds, 0.1f);
            speed.y = up;
            return speed;
        }

        private static Vector3 CornerOf(VoxelBox box) => new Vector3(box.LowX, box.LowY, box.LowZ);

        private static Vector3 MiddleOf(VoxelBox box) =>
            new Vector3(box.LowX + box.HighX, box.LowY + box.HighY, box.LowZ + box.HighZ) / 2f;

        private static Vector3 Outward(FaceDirection side)
        {
            Vector3 outward = Vector3.zero;
            outward[(int)side / 2] = (int)side % 2 == 0 ? 1f : -1f;
            return outward;
        }

        private static int DepthOf(VoxelBox box, FaceDirection side) => ((int)side / 2) switch
        {
            0 => box.HighX - box.LowX,
            1 => box.HighY - box.LowY,
            _ => box.HighZ - box.LowZ,
        };

        private static float Between(System.Random random, float low, float high) => low + ((high - low) * (float)random.NextDouble());
    }
}
