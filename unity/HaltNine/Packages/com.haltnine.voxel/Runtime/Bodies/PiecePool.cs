#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// The pieces that cuts leave behind. They are made of the voxels that were really there, fall,
    /// scatter and lie still. When all are in use, the oldest is used again.
    /// </summary>
    public sealed class PiecePool : MonoBehaviour
    {
        // A piece that rocks forever would keep the physics running, so it is stopped after this.
        private const float LongestSeconds = 5f;

        private readonly List<Piece> _pieces = new List<Piece>();
        private VoxelPalette _palette = null!;
        private StepLoop _steps = null!;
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

        public static PiecePool Create(int most, VoxelPalette palette, Material material, StepLoop steps, Transform? parent)
        {
            var holder = new GameObject("Pieces");
            holder.transform.SetParent(parent, false);
            var pool = holder.AddComponent<PiecePool>();
            pool._palette = palette;
            pool._steps = steps;
            for (int i = 0; i < most; i++)
            {
                Piece piece = Piece.Create(holder.transform, material);
                steps.Add(piece.Body);
                pool._pieces.Add(piece);
            }

            return pool;
        }

        /// <summary>
        /// Cuts the box out of the prop and throws its pieces out of the side it was cut from.
        /// </summary>
        /// <param name="cut">Which cut of this bag it is. It decides how the box breaks, and is the pieces' name in a saved desk.</param>
        public void Cut(VoxelProp prop, VoxelBox removed, FaceDirection side, int cut)
        {
            List<VoxelBox> boxes = PieceSplitter.Split(prop.Volume, removed, cut);
            var random = new System.Random(cut);
            Vector3 outward = prop.transform.rotation * Outward(side);
            var middle = new Vector3(removed.LowX + removed.HighX, removed.LowY + removed.HighY, removed.LowZ + removed.HighZ) / 2f;

            // Pieces start just outside the hole. Inside it they would stick in the bag's own shape.
            Vector3 clear = outward * ((DepthOf(removed, side) * prop.VoxelMillimetres / 1000f) + 0.004f);
            for (int i = 0; i < boxes.Count; i++)
            {
                Piece piece = Take(prop, boxes[i], cut, i);
                Vector3 offset = prop.ToScene(MiddleOf(boxes[i])) - prop.ToScene(middle);
                Vector3 spread = Vector3.ProjectOnPlane(offset, outward) * 9f;
                piece.transform.SetPositionAndRotation(prop.ToScene(MiddleOf(boxes[i])) + clear, prop.transform.rotation);
                piece.Body.position = piece.transform.position;
                piece.Body.rotation = piece.transform.rotation;
                piece.Body.linearVelocity = (outward * Between(random, 0.35f, 1.1f)) + spread + (Vector3.up * Between(random, 0.1f, 0.7f));
                piece.Body.angularVelocity = new Vector3(Between(random, -14f, 14f), Between(random, -14f, 14f), Between(random, -14f, 14f));
                piece.Body.WakeUp();
            }

            prop.Remove(removed);
        }

        /// <summary>Puts the pieces of an earlier cut back, for a saved desk. Call it before the box is removed.</summary>
        /// <param name="place">Gives the resting place of a piece by its number, or null when it is gone.</param>
        public void Lay(VoxelProp prop, VoxelBox removed, int cut, System.Func<int, Pose?> place)
        {
            List<VoxelBox> boxes = PieceSplitter.Split(prop.Volume, removed, cut);
            for (int i = 0; i < boxes.Count; i++)
            {
                if (place(i) is not { } pose)
                {
                    continue;
                }

                Piece piece = Take(prop, boxes[i], cut, i);
                piece.transform.SetPositionAndRotation(pose.position, pose.rotation);
                piece.Body.position = pose.position;
                piece.Body.rotation = pose.rotation;
                piece.Body.Sleep();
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
                if (piece.gameObject.activeSelf && !piece.Body.IsSleeping())
                {
                    piece.SecondsAwake += Time.deltaTime;
                    if (piece.SecondsAwake > LongestSeconds)
                    {
                        piece.Body.Sleep();
                    }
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

        private Piece Take(VoxelProp prop, VoxelBox box, int cut, int number)
        {
            Piece piece = _pieces[_next];
            _next = (_next + 1) % _pieces.Count;
            piece.Become(prop, box, _palette, cut, number);
            return piece;
        }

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
