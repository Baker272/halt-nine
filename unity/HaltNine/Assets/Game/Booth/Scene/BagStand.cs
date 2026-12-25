#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Bags;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Meshing;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The passenger's bag on the desk, exactly as the Observation shows it. It falls and rocks like a
    /// real thing and still ends at the one place where it belongs. When it is open, its front lies on
    /// the desk before it, and taps on the front count as taps on the closed bag.
    /// </summary>
    internal sealed class BagStand : MonoBehaviour
    {
        /// <summary>Every landing is over after this.</summary>
        public const float LongestLanding = 1.2f;

        private const float FreeSeconds = 0.65f;
        private const float EaseFrom = 0.06f;
        private const float CalmLanding = 0.6f;
        private const float ArrivesAfter = 0.55f;
        private const float OrdinaryKilograms = 9f;

        // How far a full blow rocks and lifts an ordinary bag. A heavy one gives way less.
        private const float RockSpeed = 46f;
        private const float HopSpeed = 0.42f;
        private const float LidRocks = 0.75f;

        private static readonly Vector3 DropFrom = new Vector3(-0.16f, 0.2f, 0.02f);

        private readonly List<Flank> _front = new List<Flank>();
        private readonly List<Latch> _latches = new List<Latch>();
        private readonly Lid _lid = new Lid();
        private readonly Spring _nod = new Spring(3.6f, 0.2f, 0.01f);
        private readonly Spring _roll = new Spring(4.1f, 0.2f, 0.01f);
        private readonly Jump _hop = new Jump(9.8f, 5f, 0.28f);
        private Shelf _shelf = null!;
        private StepLoop _steps = null!;
        private PiecePool _pieces = null!;
        private VoxelProp? _body;
        private Rigidbody? _weight;
        private BagView? _bag;
        private int _person;
        private float _raised;
        private float _landing = -1f;
        private bool _hasLanded;
        private float _wait;

        /// <summary>Something heavy hit the desk. From 0 to 1.</summary>
        public event Action<float>? Hit;

        /// <summary>The front came down.</summary>
        public event Action? LidDown;

        public bool IsStill => _lid.IsStill && _landing < 0f && !IsRocking && _latches.Count == 0;

        /// <summary>How heavy it feels: like any bag until it was weighed, and then what the scale said.</summary>
        public float Kilograms { get; private set; } = OrdinaryKilograms;

        public PiecePool Pieces => _pieces;

        private bool IsRocking => !_nod.IsStill || !_roll.IsStill || !_hop.IsStill;

        /// <summary>How high above the desk the bag stands, when it stands on the scale. Its front then leans down to the desk.</summary>
        public float Raised
        {
            set
            {
                if (_raised != value)
                {
                    _raised = value;
                    Place();
                }
            }
        }

        public static BagStand Create(Shelf shelf, StepLoop steps, PiecePool pieces, Transform parent, Vector3 place)
        {
            var holder = new GameObject("Bag Stand");
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = place;
            var stand = holder.AddComponent<BagStand>();
            stand._shelf = shelf;
            stand._steps = steps;
            stand._pieces = pieces;
            return stand;
        }

        /// <summary>Shows this state. What changed since the last one moves there, unless it should be there at once.</summary>
        /// <param name="lying">Loose pieces of this bag from the last time, or null.</param>
        public void Show(PassengerView? passenger, IReadOnlyList<SavedPiece>? lying, bool atOnce)
        {
            if (passenger == null || passenger.PersonId != _person)
            {
                Clear();
            }

            if (passenger == null)
            {
                return;
            }

            Kilograms = passenger.Weight is { } weight ? weight.Value.Number / 1000f : OrdinaryKilograms;
            BagView next = passenger.Bag;
            VoxelVolume shown = next.Opened ?? next.Closed;
            bool isNew = _body == null;
            bool wasCut = _bag != null && next.Cuts.Count > _bag.Cuts.Count;
            if (_body == null)
            {
                _person = passenger.PersonId;
                Build(next, shown);
            }
            else if (!ReferenceEquals(_body.Volume, shown))
            {
                Land();
                bool sameShape = _front.Count > 0 == (next.Opened != null);
                _body.Change(shown, sameShape ? next.ChangedInOpened ?? next.ChangedInClosed : shown.Bounds);
                if (!sameShape)
                {
                    VoxelBody.SetShape(_body.gameObject, shown, VoxelBody.MostBagBoxes, _body.VoxelMillimetres, _body.Pivot, "leather");
                }
            }

            ShowFront(next, wasCut);
            _bag = next;
            if (next.Opened != null && !_lid.IsOpen)
            {
                _lid.Open();
                if (!atOnce && !Options.ReducedMotion)
                {
                    FlickLatches(next);
                }
            }

            if (wasCut)
            {
                Scatter(next, next.Cuts.Count - 1);
            }

            if (atOnce)
            {
                Finish();
            }

            Place();
            if (isNew && lying != null && lying.Count > 0)
            {
                _pieces.Lay(lying, next.Pieces, _body!);
            }
        }

        public void Finish()
        {
            _lid.Finish();
            DropLatches();
            Land();
            _nod.Finish();
            _roll.Finish();
            _hop.Finish();
            PoseBody();
            Place();
        }

        /// <summary>
        /// The desk was hit. The bag hops, rocks from edge to edge and stands again where it stood. Until
        /// it was weighed it does that like any other bag.
        /// </summary>
        /// <param name="sideways">Which way the blow went, from -1 for left to 1 for right.</param>
        public void Jolt(float strength, float sideways, System.Random random)
        {
            // While it lands, the blow is its own.
            if (_body == null || _landing >= 0f)
            {
                return;
            }

            float give = strength * Mathf.Min(1.2f, OrdinaryKilograms / Mathf.Max(1f, Kilograms));
            _hop.Kick(HopSpeed * give);
            _nod.Kick(Between(random, 0.5f, 1f) * (random.Next(2) == 0 ? -1f : 1f) * RockSpeed * give);
            _roll.Kick((Between(random, -0.6f, 0.6f) - (sideways * 0.6f)) * RockSpeed * give);
        }

        /// <summary>What the ray meets first: a voxel of the closed bag, and the found thing it belongs to, if any.</summary>
        public bool TryTap(Ray ray, out Cut cut, out BagItemView? item, out float distance)
        {
            distance = float.MaxValue;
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
                    voxel = inFront + CornerOf(flank.Box);
                    side = sideOfFront;
                    item = null;
                }
            }

            if (nearest == float.MaxValue)
            {
                return false;
            }

            distance = nearest;
            cut = _bag.CutAt(voxel.x, voxel.y, voxel.z, side);
            return true;
        }

        private void Update()
        {
            if (_landing >= 0f)
            {
                Fall();
            }

            if (!_lid.IsStill)
            {
                if (_lid.Tick(Time.deltaTime))
                {
                    _pieces.Wake();

                    // The front pulls at its hinge, so the bag nods after it.
                    _nod.Kick(-RockSpeed * LidRocks * Mathf.Min(1.2f, OrdinaryKilograms / Mathf.Max(1f, Kilograms)));
                    LidDown?.Invoke();
                }

                Place();
            }

            MoveLatches(Time.deltaTime);
            if (_landing < 0f && IsRocking)
            {
                _nod.Tick(Time.deltaTime);
                _roll.Tick(Time.deltaTime);
                _hop.Tick(Time.deltaTime);
                PoseBody();
            }
        }

        /// <summary>A box that rocks stands on one of its edges, so it is lifted by as much as that edge would sink.</summary>
        private void PoseBody()
        {
            if (_body == null || _landing >= 0f)
            {
                return;
            }

            float lift = (Mathf.Abs(Mathf.Sin(_nod.Value * Mathf.Deg2Rad)) * _body.Volume.SizeZ / 2f) +
                (Mathf.Abs(Mathf.Sin(_roll.Value * Mathf.Deg2Rad)) * _body.Volume.SizeX / 2f);
            _body.transform.localPosition = new Vector3(0f, _hop.Height + (lift * Shelf.Voxel), 0f);
            _body.transform.localRotation = Quaternion.Euler(_nod.Value, 0f, _roll.Value);
        }

        private void FlickLatches(BagView bag)
        {
            DropLatches();
            byte steel = _shelf.Material("steel");
            byte brass = _shelf.Material("brass");
            foreach (VoxelBox box in Latch.FindOn(bag.Closed, steel, brass))
            {
                Transform on = _body!.transform;
                Vector3 corner = CornerOf(box) - _body.Pivot;
                foreach (Flank flank in _front)
                {
                    if (flank.Box.Contains(box))
                    {
                        on = flank.Prop.transform;
                        corner = CornerOf(box) - CornerOf(flank.Box) - flank.Prop.Pivot;
                    }
                }

                _latches.Add(new Latch(_shelf, Latch.TongueOf(bag.Closed, box, steel, brass), on, corner * Shelf.Voxel, _latches.Count * 0.09f));
            }
        }

        private void MoveLatches(float seconds)
        {
            for (int i = _latches.Count - 1; i >= 0; i--)
            {
                if (_latches[i].Move(seconds, _lid.HasHit))
                {
                    Remove(_latches[i].Shown);
                    _latches.RemoveAt(i);
                }
            }
        }

        private void DropLatches()
        {
            foreach (Latch latch in _latches)
            {
                Remove(latch.Shown);
            }

            _latches.Clear();
        }

        private void Build(BagView bag, VoxelVolume shown)
        {
            var pivot = new Vector3(shown.SizeX / 2f, 0f, shown.SizeZ / 2f);
            _body = _shelf.Put("Bag", shown, 5, pivot, transform, DropFrom);
            _body.gameObject.layer = StageLayers.Bag;

            // An ordinary bag of this model. Its own balance would give a smuggler away before the scale does.
            _weight = VoxelBody.Add(_body.gameObject, shown, bag.EmptyBag, VoxelBody.MostBagBoxes, _body.VoxelMillimetres, pivot, "leather");
            _steps.Add(_weight);
            _body.gameObject.AddComponent<Thud>().Touched = Thump;
            var random = new System.Random(_person);
            _body.transform.localRotation = Quaternion.Euler(0f, Between(random, -14f, 14f), Between(random, 7f, 13f));
            _weight.position = _body.transform.position;
            _weight.rotation = _body.transform.rotation;
            _landing = 0f;
            _hasLanded = false;
            _lid.Shut();

            // Its owner has to reach the window first.
            _wait = ArrivesAfter;
            _weight.isKinematic = true;
            _body.gameObject.SetActive(false);
        }

        private void Launch()
        {
            _body!.gameObject.SetActive(true);
            if (Options.ReducedMotion)
            {
                // No fall and no rocking: it only sinks the last bit onto the desk.
                _body.transform.localPosition = new Vector3(0f, EaseFrom, 0f);
                _body.transform.localRotation = Quaternion.identity;
                _landing = FreeSeconds;
                Hit?.Invoke(CalmLanding);
                return;
            }

            var random = new System.Random(_person);
            _weight!.isKinematic = false;
            _weight.linearVelocity = transform.rotation * new Vector3(0.55f, 0.35f, 0f);
            _weight.angularVelocity = transform.rotation * new Vector3(0f, Between(random, -0.6f, 0.6f), -1.2f);
            _weight.WakeUp();
        }

        /// <summary>Free at first, then drawn to its place. A tap or the time limit ends it there.</summary>
        private void Fall()
        {
            if (_wait > 0f)
            {
                _wait -= Time.deltaTime;
                if (_wait <= 0f)
                {
                    Launch();
                }

                return;
            }

            _landing += Time.deltaTime;
            if (_landing >= LongestLanding)
            {
                Land();
                return;
            }

            if (_landing > FreeSeconds)
            {
                if (!_weight!.isKinematic)
                {
                    _weight.isKinematic = true;
                }

                float follow = 1f - Mathf.Exp(-13f * Time.deltaTime);
                Transform body = _body!.transform;
                body.localPosition = Vector3.Lerp(body.localPosition, Vector3.zero, follow);
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, follow);
            }
        }

        private void Land()
        {
            if (_landing < 0f || _body == null)
            {
                return;
            }

            _landing = -1f;
            _wait = 0f;
            _body.gameObject.SetActive(true);
            _weight!.isKinematic = true;
            _body.transform.localPosition = Vector3.zero;
            _body.transform.localRotation = Quaternion.identity;
        }

        private void Thump(Collision touch)
        {
            if (_landing < 0f || _landing > FreeSeconds)
            {
                return;
            }

            float speed = touch.relativeVelocity.magnitude;
            if (speed > 0.25f)
            {
                Hit?.Invoke(Mathf.Clamp01(speed / 2.4f) * (_hasLanded ? 0.3f : 0.7f));
                _hasLanded = true;
            }
        }

        private void Scatter(BagView bag, int index)
        {
            BagCut cut = bag.Cuts[index];
            VoxelVolume taken = bag.Pieces[index];
            foreach (Flank flank in _front)
            {
                if (flank.Box.Contains(cut.Removed))
                {
                    // Seen from the front alone, the hole is nearer to the corner.
                    var moved = new VoxelBox(
                        cut.Removed.LowX - flank.Box.LowX, cut.Removed.LowY - flank.Box.LowY, cut.Removed.LowZ - flank.Box.LowZ,
                        cut.Removed.HighX - flank.Box.LowX, cut.Removed.HighY - flank.Box.LowY, cut.Removed.HighZ - flank.Box.LowZ);
                    _pieces.Throw(flank.Prop, taken, moved, cut.Face, index);
                    return;
                }
            }

            _pieces.Throw(_body!, taken, cut.Removed, cut.Face, index);
        }

        private void ShowFront(BagView bag, bool wasCut)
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
                    Rigidbody body = VoxelBody.Add(prop.gameObject, part, bag.EmptyBag, VoxelBody.MostItemBoxes, prop.VoxelMillimetres, prop.Pivot, "leather");
                    body.isKinematic = true;
                    _steps.Add(body);
                    _front.Add(new Flank(box, prop, body));
                }
            }
            else if (wasCut)
            {
                foreach (Flank flank in _front)
                {
                    VoxelVolume part = bag.Closed.CopyOf(flank.Box);
                    flank.Prop.Change(part, part.Bounds);
                }
            }

            // A front that was cut last lies with its outside up, so that the hole can be seen.
            foreach (Flank flank in _front)
            {
                flank.IsTurnedOver = bag.Cuts.Count > 0 && flank.Box.Contains(bag.Cuts[bag.Cuts.Count - 1].Removed);
            }

            if (wasCut)
            {
                _lid.Finish();
                DropLatches();
                Place();
            }
        }

        private void Place()
        {
            if (_body == null)
            {
                return;
            }

            float down = _lid.Angle / Lid.LyingFlat;
            foreach (Flank flank in _front)
            {
                // The hinge is the lower edge of the front. On the way down it sinks onto the desk.
                var hinge = new Vector3(
                    ((flank.Box.LowX + flank.Box.HighX) / 2f) - (_body.Volume.SizeX / 2f),
                    flank.Box.LowY * (1f - Mathf.Clamp01(down)),
                    flank.Box.LowZ - (_body.Volume.SizeZ / 2f));
                Transform front = flank.Prop.transform;
                float slope = Mathf.Asin(Mathf.Clamp01(_raised / (flank.Prop.Size.y * Shelf.Voxel))) * Mathf.Rad2Deg;
                Quaternion lying = Quaternion.Euler(_lid.Angle - (slope * Mathf.Clamp01(down)), 0f, 0f);
                front.localPosition = hinge * Shelf.Voxel;
                front.localRotation = lying;
                if (flank.IsTurnedOver)
                {
                    // Turned around its own middle, so it covers the same place with its other side up.
                    var middle = new Vector3(0f, flank.Prop.Size.y / 2f, flank.Prop.Size.z / 2f);
                    Quaternion over = lying * Quaternion.Euler(180f, 0f, 0f);
                    front.localPosition += ((lying * middle) - (over * middle)) * Shelf.Voxel;
                    front.localRotation = over;
                }
            }
        }

        private void Clear()
        {
            if (_body != null)
            {
                _steps.Remove(_weight!);
                Remove(_body.gameObject);
            }

            foreach (Flank flank in _front)
            {
                _steps.Remove(flank.Body);
                Remove(flank.Prop.gameObject);
            }

            _pieces.Clear();
            DropLatches();
            _lid.Shut();
            _nod.JumpTo(0f);
            _roll.JumpTo(0f);
            _hop.Finish();
            _front.Clear();
            _body = null;
            _weight = null;
            _bag = null;
            _person = 0;
            _landing = -1f;
        }

        // Destroy waits until the end of the frame, and nobody should see or tap it until then.
        private static void Remove(GameObject thing)
        {
            thing.SetActive(false);
            Destroy(thing);
        }

        private static Vector3Int CornerOf(VoxelBox box) => new Vector3Int(box.LowX, box.LowY, box.LowZ);

        private static float DistanceTo(VoxelProp prop, Vector3Int voxel, Ray ray) =>
            Vector3.Distance(ray.origin, prop.ToScene(voxel + (Vector3.one * 0.5f)));

        private static bool IsIn(VoxelBox box, Vector3Int at) =>
            at.x >= box.LowX && at.x < box.HighX && at.y >= box.LowY && at.y < box.HighY && at.z >= box.LowZ && at.z < box.HighZ;

        private static float Between(System.Random random, float low, float high) => low + ((high - low) * (float)random.NextDouble());

        /// <summary>One part of the front, with its place in the closed bag.</summary>
        private sealed class Flank
        {
            public Flank(VoxelBox box, VoxelProp prop, Rigidbody body)
            {
                Box = box;
                Prop = prop;
                Body = body;
            }

            public VoxelBox Box { get; }

            public VoxelProp Prop { get; }

            public Rigidbody Body { get; }

            public bool IsTurnedOver { get; set; }
        }
    }

    /// <summary>Tells when a body touches something. Only a component can hear that from the engine.</summary>
    internal sealed class Thud : MonoBehaviour
    {
        public Action<Collision>? Touched { get; set; }

        private void OnCollisionEnter(Collision touch) => Touched?.Invoke(touch);
    }
}
