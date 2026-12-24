#nullable enable
using System.Collections.Generic;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The passenger's bag on the desk, exactly as the Observation shows it. When it is open, its
    /// front lies on the desk before it, and taps on the front count as taps on the closed bag.
    /// </summary>
    internal sealed class BagStand : MonoBehaviour
    {
        private const float LyingFlat = -90f;
        private const float DropHeight = 0.16f;

        private readonly List<Flank> _front = new List<Flank>();
        private readonly Spring _swing = new Spring(1.6f, 0.35f, 0.02f);
        private readonly Spring _drop = new Spring(2.6f, 0.75f, 0.0002f);
        private Shelf _shelf = null!;
        private VoxelProp? _body;
        private BagView? _bag;
        private int _person;

        public bool IsStill => _swing.IsStill && _drop.IsStill;

        public static BagStand Create(Shelf shelf, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Bag Stand");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var stand = holder.AddComponent<BagStand>();
            stand._shelf = shelf;
            return stand;
        }

        /// <summary>Shows this state. What changed since the last one moves there, unless it should be there at once.</summary>
        public void Show(PassengerView? passenger, bool atOnce)
        {
            if (passenger == null || passenger.PersonId != _person)
            {
                Clear();
            }

            if (passenger == null)
            {
                return;
            }

            BagView next = passenger.Bag;
            VoxelVolume shown = next.Opened ?? next.Closed;
            if (_body == null)
            {
                _person = passenger.PersonId;
                var pivot = new Vector3(shown.SizeX / 2f, 0f, shown.SizeZ / 2f);
                _body = _shelf.Put("Bag", shown, 5, pivot, transform, Vector3.zero);
                _body.gameObject.layer = StageLayers.Bag;
                _drop.JumpTo(DropHeight);
                _drop.Target = 0f;
                _swing.JumpTo(0f);
            }
            else if (!ReferenceEquals(_body.Volume, shown))
            {
                bool wasOpen = _front.Count > 0;
                bool sameShape = wasOpen == (next.Opened != null);
                _body.Change(shown, sameShape ? next.ChangedInOpened ?? next.ChangedInClosed : shown.Bounds);
            }

            ShowFront(next);
            _bag = next;
            _swing.Target = next.Opened != null ? LyingFlat : 0f;
            if (atOnce)
            {
                Finish();
            }

            Place();
        }

        public void Finish()
        {
            _swing.Finish();
            _drop.Finish();
            Place();
        }

        /// <summary>What the ray meets first: a voxel of the closed bag, and the found thing it belongs to, if any.</summary>
        public bool TryTap(Ray ray, out Cut cut, out BagItemView? item)
        {
            cut = null!;
            item = null;
            if (_body == null || _bag == null)
            {
                return false;
            }

            float nearest = float.MaxValue;
            Vector3Int voxel = default;
            FaceDirection side = default;
            if (VoxelTap.TryHit(_body, ray, out Vector3Int inBody, out FaceDirection sideOfBody))
            {
                nearest = DistanceTo(_body, inBody, ray);
                voxel = inBody;
                side = sideOfBody;
                foreach (BagItemView one in _bag.Items)
                {
                    if (IsIn(one.Box, inBody))
                    {
                        item = one;
                    }
                }
            }

            foreach (Flank flank in _front)
            {
                if (VoxelTap.TryHit(flank.Prop, ray, out Vector3Int inFront, out FaceDirection sideOfFront) &&
                    DistanceTo(flank.Prop, inFront, ray) < nearest)
                {
                    nearest = DistanceTo(flank.Prop, inFront, ray);
                    voxel = inFront + new Vector3Int(flank.Box.LowX, flank.Box.LowY, flank.Box.LowZ);
                    side = sideOfFront;
                    item = null;
                }
            }

            if (nearest == float.MaxValue)
            {
                return false;
            }

            cut = _bag.CutAt(voxel.x, voxel.y, voxel.z, side);
            return true;
        }

        private void Update()
        {
            if (!IsStill)
            {
                _swing.Tick(Time.deltaTime);
                _swing.StopAt(LyingFlat, isUpper: false, bounce: 0.3f);
                _drop.Tick(Time.deltaTime);
                _drop.StopAt(0f, isUpper: false, bounce: 0.25f);
                Place();
            }
        }

        private void ShowFront(BagView bag)
        {
            if (bag.Opened == null)
            {
                return;
            }

            if (_front.Count == 0)
            {
                foreach (VoxelBox box in bag.Front)
                {
                    VoxelVolume part = bag.Closed.CopyOf(box);
                    VoxelProp prop = _shelf.Put("Front", part, 5, new Vector3(part.SizeX / 2f, 0f, 0f), transform, Vector3.zero);
                    prop.gameObject.layer = StageLayers.Bag;
                    _front.Add(new Flank(box, prop));
                }
            }
            else if (!ReferenceEquals(_bag?.Closed, bag.Closed))
            {
                foreach (Flank flank in _front)
                {
                    VoxelVolume part = bag.Closed.CopyOf(flank.Box);
                    flank.Prop.Change(part, part.Bounds);
                }
            }
        }

        private void Place()
        {
            if (_body == null)
            {
                return;
            }

            _body.transform.localPosition = new Vector3(0f, _drop.Value, 0f);
            float down = _swing.Value / LyingFlat;
            foreach (Flank flank in _front)
            {
                // The hinge is the lower edge of the front. On the way down it sinks onto the desk.
                var hinge = new Vector3(
                    ((flank.Box.LowX + flank.Box.HighX) / 2f) - (_body.Volume.SizeX / 2f),
                    flank.Box.LowY * (1f - Mathf.Clamp01(down)),
                    flank.Box.LowZ - (_body.Volume.SizeZ / 2f));
                flank.Prop.transform.localPosition = (hinge * Shelf.Voxel) + new Vector3(0f, _drop.Value, 0f);
                flank.Prop.transform.localRotation = Quaternion.Euler(_swing.Value, 0f, 0f);
            }
        }

        private void Clear()
        {
            if (_body != null)
            {
                Remove(_body.gameObject);
            }

            foreach (Flank flank in _front)
            {
                Remove(flank.Prop.gameObject);
            }

            _front.Clear();
            _body = null;
            _bag = null;
            _person = 0;
        }

        // Destroy waits until the end of the frame, and nobody should see or tap it until then.
        private static void Remove(GameObject thing)
        {
            thing.SetActive(false);
            Destroy(thing);
        }

        private static float DistanceTo(VoxelProp prop, Vector3Int voxel, Ray ray) =>
            Vector3.Distance(ray.origin, prop.ToScene(voxel + (Vector3.one * 0.5f)));

        private static bool IsIn(VoxelBox box, Vector3Int at) =>
            at.x >= box.LowX && at.x < box.HighX && at.y >= box.LowY && at.y < box.HighY && at.z >= box.LowZ && at.z < box.HighZ;

        /// <summary>One part of the front, with its place in the closed bag.</summary>
        private readonly struct Flank
        {
            public Flank(VoxelBox box, VoxelProp prop)
            {
                Box = box;
                Prop = prop;
            }

            public VoxelBox Box { get; }

            public VoxelProp Prop { get; }
        }
    }
}
