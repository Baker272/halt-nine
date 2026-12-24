#nullable enable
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
        private readonly Collider[] _found = new Collider[8];
        private Transform _desk = null!;
        private Bounds _top;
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

        /// <param name="desk">Saved places are counted from this object.</param>
        /// <param name="top">Where on the desk pieces should come to rest, in the desk's own space. Its upper side is the desk top.</param>
        public static PiecePool Create(
            int most, Transform desk, Bounds top, VoxelPalette palette, Material material, StepLoop steps, Transform? parent)
        {
            var holder = new GameObject("Pieces");
            holder.transform.SetParent(parent, false);
            var pool = holder.AddComponent<PiecePool>();
            pool._palette = palette;
            pool._steps = steps;
            pool._desk = desk;
            pool._top = top;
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
        /// <param name="cut">Which cut of this bag it is. It decides how things break.</param>
        public void Throw(VoxelProp prop, VoxelVolume taken, VoxelBox removed, FaceDirection side, int cut)
        {
            List<VoxelBox> boxes = PieceSplitter.Split(taken, cut);
            var random = new System.Random(cut);
            Quaternion rotation = prop.transform.rotation;
            Vector3 outward = rotation * Outward(side);
            KnockLoose(prop, removed, outward, random);

            // Pieces start just outside the hole. Inside it they would stick in the bag's own shape.
            Vector3 clear = outward * ((DepthOf(removed, side) * prop.VoxelMillimetres / 1000f) + 0.004f);
            for (int i = 0; i < boxes.Count; i++)
            {
                Piece piece = Take(prop, taken, boxes[i], cut);
                Vector3 start = prop.ToScene(CornerOf(removed) + MiddleOf(boxes[i])) + clear;
                Put(piece, start, rotation);
                piece.Body.linearVelocity = Toss(start, LandingPlace(start, outward, random), UpSpeed(outward, 0.1f, 0.75f, random));
                piece.Body.angularVelocity = new Vector3(Between(random, -10f, 10f), Between(random, -10f, 10f), Between(random, -10f, 10f));
                piece.Body.WakeUp();
            }
        }

        /// <summary>
        /// The pieces as they last lay still, for the view data of a save. Pieces that never landed
        /// are left out.
        /// </summary>
        public List<SavedPiece> Save()
        {
            var saved = new List<SavedPiece>();
            foreach (Piece piece in InUse)
            {
                NoteIfStill(piece);
                if (piece.LastStill is { } pose)
                {
                    saved.Add(new SavedPiece(piece.Cut, piece.Box, pose));
                }
            }

            return saved;
        }

        /// <summary>Lays saved pieces out again, still and in the same places on the desk.</summary>
        /// <param name="taken">What each cut took out, in the order of the cuts. BagView.Pieces has it.</param>
        public void Lay(IEnumerable<SavedPiece> saved, IReadOnlyList<VoxelVolume> taken, VoxelProp prop)
        {
            foreach (SavedPiece one in saved)
            {
                // Pieces of a bag that is not there any more, or of a model that changed, are only mess.
                if (one.Cut >= taken.Count || !taken[one.Cut].Bounds.Contains(one.Box) || taken[one.Cut].CountSolid(one.Box) == 0)
                {
                    continue;
                }

                Piece piece = Take(prop, taken[one.Cut], one.Box, one.Cut);
                piece.LastStill = one.OnDesk;
                Put(piece, _desk.TransformPoint(one.OnDesk.position), _desk.rotation * one.OnDesk.rotation);
                piece.Body.Sleep();
            }
        }

        /// <summary>
        /// Wakes every piece, so that none hangs in the air. Call it when something they may lie on
        /// moves or goes away: the front swings down, the bag leaves, the desk shakes.
        /// </summary>
        public void Wake()
        {
            foreach (Piece piece in InUse)
            {
                piece.SecondsAwake = 0f;
                piece.Body.WakeUp();
            }
        }

        /// <summary>Takes all pieces away. Call it when the passenger leaves.</summary>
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
                if (!piece.gameObject.activeSelf)
                {
                    continue;
                }

                if (_desk.InverseTransformPoint(piece.transform.position).y < _top.max.y - LostBelow)
                {
                    piece.gameObject.SetActive(false);
                }
                else if (piece.Body.IsSleeping())
                {
                    NoteIfStill(piece);
                }
                else
                {
                    piece.SecondsAwake += Time.deltaTime;
                    if (piece.SecondsAwake > LongestSeconds && piece.IsTouchingSomething(_found))
                    {
                        piece.Body.Sleep();
                    }
                }
            }
        }

        private void NoteIfStill(Piece piece)
        {
            if (piece.Body.IsSleeping())
            {
                piece.SecondsAwake = 0f;
                piece.LastStill = new Pose(
                    _desk.InverseTransformPoint(piece.transform.position), Quaternion.Inverse(_desk.rotation) * piece.transform.rotation);
            }
        }

        /// <summary>
        /// Knocks pieces off the place where a hole opens. The shape of a bag is only a few boxes that
        /// may still cover the hole, so waking them would not be enough.
        /// </summary>
        private void KnockLoose(VoxelProp prop, VoxelBox removed, Vector3 outward, System.Random random)
        {
            const float Around = 0.02f;
            float metres = prop.VoxelMillimetres / 1000f;
            var size = new Vector3(removed.HighX - removed.LowX, removed.HighY - removed.LowY, removed.HighZ - removed.LowZ);
            var place = new Bounds(MiddleOf(removed) - prop.Pivot, size + (Vector3.one * (2f * Around / metres)));
            foreach (Piece piece in InUse)
            {
                Vector3 position = piece.transform.position;
                if (place.Contains(prop.ToVoxels(position) - prop.Pivot))
                {
                    piece.SecondsAwake = 0f;
                    piece.Body.WakeUp();
                    piece.Body.linearVelocity = Toss(position, LandingPlace(position, outward, random), UpSpeed(outward, 0.6f, 1.1f, random));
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

        private Piece Take(VoxelProp prop, VoxelVolume taken, VoxelBox box, int cut)
        {
            Piece piece = _pieces[_next];
            _next = (_next + 1) % _pieces.Count;
            piece.Become(taken, box, prop.VoxelMillimetres, _palette, cut);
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
            // What flies up from the top of a bag has to clear it, so it goes to the front of the desk.
            bool isUp = IsUpOrDown(outward);
            Vector3 flat = isUp ? -_desk.forward : Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
            Vector3 place = start
                + (flat * Between(random, LeastReach, MostReach))
                + (Vector3.Cross(Vector3.up, flat) * Between(random, -SideReach, SideReach));
            Vector3 onDesk = _desk.InverseTransformPoint(place);
            if (isUp)
            {
                onDesk.z = _top.min.z;
            }

            return _desk.TransformPoint(new Vector3(
                Inside(onDesk.x, _top.min.x, _top.max.x, random),
                _top.max.y,
                Inside(onDesk.z, _top.min.z, _top.max.z, random)));
        }

        /// <summary>Keeps a place off the edge. Places beyond it are spread a little, or they would all land in one line.</summary>
        private static float Inside(float place, float low, float high, System.Random random)
        {
            low += EdgeMargin;
            high -= EdgeMargin;
            return place < low ? low + Between(random, 0f, 0.02f) : place > high ? high - Between(random, 0f, 0.02f) : place;
        }

        private static float UpSpeed(Vector3 outward, float low, float high, System.Random random) =>
            IsUpOrDown(outward) ? Between(random, 1.3f, 1.8f) : Between(random, low, high);

        private static bool IsUpOrDown(Vector3 outward) => Mathf.Abs(outward.y) > 0.9f;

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
