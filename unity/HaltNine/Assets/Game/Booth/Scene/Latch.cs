#nullable enable
using System.Collections.Generic;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The tongue of a latch that flicks open. It is a copy of the latch on the bag, which is there only
    /// while it moves, so nothing about the bag itself changes.
    /// </summary>
    internal sealed class Latch
    {
        // Most latches are a tongue of steel that touches brass. The lines of a label are steel too, but on paper.
        private const int FewestVoxels = 4;
        private const int MostVoxels = 64;

        // Some are one plain plate of brass on the front. Buckles have a hole, and corners are no rectangles.
        private const int FewestInPlate = 20;
        private const int LongestPlate = 10;

        private const float FlickedOpen = 118f;
        private const float FlickSpeed = 2600f;

        private readonly Spring _turn = new Spring(5f, 0.3f, 0.5f);
        private readonly Vector3 _way;
        private float _wait;
        private bool _isBack;

        /// <param name="tongue">The voxels of the latch, one of them thick.</param>
        /// <param name="corner">The low corner of the latch on the thing that carries it, in metres.</param>
        public Latch(Shelf shelf, VoxelVolume tongue, Transform on, Vector3 corner, float after)
        {
            // One on top of the bag turns around its far edge, one on the front around its lower edge.
            bool isOnTop = tongue.SizeY < tongue.SizeZ;
            _way = isOnTop ? Vector3.right : Vector3.left;
            Vector3 hinge = isOnTop ? new Vector3(0f, tongue.SizeY, tongue.SizeZ) : Vector3.zero;
            VoxelProp prop = shelf.Put("Latch", tongue, 5, hinge, on, corner + (hinge * Shelf.Voxel));
            Shown = prop.gameObject;
            Shown.layer = StageLayers.Bag;
            Shown.SetActive(false);
            _wait = after;
        }

        public GameObject Shown { get; }

        /// <summary>The metal of one latch, without the leather around it.</summary>
        public static VoxelVolume TongueOf(VoxelVolume bag, VoxelBox box, byte steel, byte brass)
        {
            var tongue = new VoxelVolume(box.HighX - box.LowX, box.HighY - box.LowY, box.HighZ - box.LowZ);
            for (int x = 0; x < tongue.SizeX; x++)
            {
                for (int y = 0; y < tongue.SizeY; y++)
                {
                    for (int z = 0; z < tongue.SizeZ; z++)
                    {
                        byte there = bag[box.LowX + x, box.LowY + y, box.LowZ + z];
                        tongue[x, y, z] = there == steel || there == brass ? there : VoxelVolume.Air;
                    }
                }
            }

            return tongue;
        }

        /// <summary>The latches of a bag, each with the edge of its frame.</summary>
        public static List<VoxelBox> FindOn(VoxelVolume bag, byte steel, byte brass)
        {
            var found = new List<VoxelBox>();
            var seen = new HashSet<(int X, int Y, int Z)>();
            var open = new Stack<(int X, int Y, int Z)>();
            for (int y = 0; y < bag.SizeY; y++)
            {
                for (int z = 0; z < bag.SizeZ; z++)
                {
                    for (int x = 0; x < bag.SizeX; x++)
                    {
                        byte metal = bag[x, y, z];
                        if ((metal == steel || metal == brass) && seen.Add((x, y, z)))
                        {
                            open.Push((x, y, z));
                            Follow(metal);
                        }
                    }
                }
            }

            return found;

            void Follow(byte metal)
            {
                (int X, int Y, int Z) low = open.Peek();
                (int X, int Y, int Z) high = low;
                int count = 0;
                bool isFramed = false;
                while (open.Count > 0)
                {
                    (int x, int y, int z) = open.Pop();
                    count++;
                    low = (Mathf.Min(low.X, x), Mathf.Min(low.Y, y), Mathf.Min(low.Z, z));
                    high = (Mathf.Max(high.X, x), Mathf.Max(high.Y, y), Mathf.Max(high.Z, z));
                    Look(x + 1, y, z);
                    Look(x - 1, y, z);
                    Look(x, y + 1, z);
                    Look(x, y - 1, z);
                    Look(x, y, z + 1);
                    Look(x, y, z - 1);
                }

                // Flat on the top or flat on the front. Anything else is no tongue.
                bool isOnTop = low.Y == high.Y && high.Z > low.Z;
                bool isOnFront = low.Z == high.Z && high.Y > low.Y;
                bool isTongue = metal == steel && isFramed && count >= FewestVoxels && count <= MostVoxels;
                int wide = high.X - low.X + 1;
                int tall = high.Y - low.Y + 1;
                bool isPlate = metal == brass && isOnFront && low.Z < bag.SizeZ / 2 &&
                    count >= FewestInPlate && count == wide * tall && wide <= LongestPlate && tall <= LongestPlate;
                if (isPlate || (isTongue && (isOnTop || isOnFront)))
                {
                    int up = isOnTop ? 0 : 1;
                    int back = isOnTop ? 1 : 0;
                    found.Add(new VoxelBox(
                        Mathf.Max(0, low.X - 1),
                        Mathf.Max(0, low.Y - up),
                        Mathf.Max(0, low.Z - back),
                        Mathf.Min(bag.SizeX, high.X + 2),
                        Mathf.Min(bag.SizeY, high.Y + 1 + up),
                        Mathf.Min(bag.SizeZ, high.Z + 1 + back)));
                }

                void Look(int x, int y, int z)
                {
                    if (bag.Contains(x, y, z))
                    {
                        byte there = bag[x, y, z];
                        isFramed |= there == brass;
                        if (there == metal && seen.Add((x, y, z)))
                        {
                            open.Push((x, y, z));
                        }
                    }
                }
            }
        }

        /// <returns>True when it lies in its frame again and can go.</returns>
        public bool Move(float seconds, bool isLidDown)
        {
            if (_wait > 0f)
            {
                _wait -= seconds;
                if (_wait > 0f)
                {
                    return false;
                }
            }

            if (!Shown.activeSelf)
            {
                Shown.SetActive(true);
                _turn.Target = FlickedOpen;
                _turn.Kick(FlickSpeed);
            }

            if (isLidDown && !_isBack)
            {
                _isBack = true;
                _turn.Target = 0f;
            }

            _turn.Tick(seconds);
            _turn.StopAt(0f, isUpper: false, bounce: 0.2f);
            _turn.StopAt(160f, isUpper: true, bounce: 0.4f);
            Shown.transform.localRotation = Quaternion.Euler(_way * _turn.Value);
            return _isBack && _turn.IsStill;
        }
    }
}
