#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Baked;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using HaltNine.Voxel.Rigs;
using HaltNine.Voxel.XRay;
using UnityEngine;

namespace HaltNine.Booth
{
    internal enum TouchedKind
    {
        Nothing,
        Bag,
        Paper,
        Stamp,
        Scale,
        Cabinet,
        Face,
    }

    /// <summary>What a finger is on.</summary>
    internal readonly struct Touched
    {
        public Touched(TouchedKind kind, float distance, Cut? cut = null, BagItemView? item = null, int document = -1, Verdict stamp = default)
        {
            Kind = kind;
            Distance = distance;
            Cut = cut;
            Item = item;
            Document = document;
            Stamp = stamp;
        }

        public TouchedKind Kind { get; }

        public float Distance { get; }

        /// <summary>For the bag: the cut that prying here would make.</summary>
        public Cut? Cut { get; }

        /// <summary>For the bag: the thing in it that was hit, or null.</summary>
        public BagItemView? Item { get; }

        public int Document { get; }

        public Verdict Stamp { get; }
    }

    /// <summary>
    /// The room: walls, window, desk and everything that always stands there. The origin is on the
    /// desk top. X runs right, Z away from the player.
    /// </summary>
    internal sealed class BoothSet : MonoBehaviour
    {
        private const int WallMillimetres = 10;
        private const int GlassWidth = 96;
        private const int GlassHeight = 74;
        private const float FullTurnGrams = 25000f;
        private const float SinkPerKilogram = 0.0006f;
        private const float DegreesPerGram = 0.0016f;
        private const float MostLean = 2.5f;
        private const float PlateTop = 12 * Shelf.Voxel;

        // Only a hard blow moves the bag and the loose pieces. A train makes the small things rattle.
        private const float HardBlow = 0.3f;
        private const float OverloadJump = 1.8f;

        // From the corner of the scale to the middle of its plate, and a little back so that the post is free.
        private static readonly Vector3 ScaleMiddle = new Vector3(36f, 0f, 19f) * Shelf.Voxel;

        private static readonly Color Lamplight = new Color(1f, 0.8f, 0.6f);

        private readonly Spring _needle = new Spring(1.4f, 0.22f, 0.05f);
        private readonly Spring _lever = new Spring(4.5f, 0.35f, 0.05f);
        private readonly Dictionary<Verdict, Transform> _stamps = new Dictionary<Verdict, Transform>();
        private readonly Dictionary<Verdict, Rattle> _rattles = new Dictionary<Verdict, Rattle>();
        private Shelf _shelf = null!;
        private RigView _scale = null!;
        private Vector3 _platformRest;
        private RigView _cabinet = null!;
        private RigView _leverRig = null!;
        private XRayGlass? _glass;
        private Light _plateOnDesk = null!;
        private Light _powerLamp = null!;
        private XRayPlate? _plate;
        private Verdict? _raised;

        // From its corner of the desk to under the bag, 0 to 1, and how far the plate gives way.
        private readonly Spring _scaleWay = new Spring(1.35f, 1f, 0.002f);
        private readonly Spring _sink = new Spring(5f, 0.25f, 0.00005f);
        private bool _isWeighed;
        private bool _hasSettled;
        private Vector2 _lean;
        private float _kilograms;
        private readonly Spring _lampX = new Spring(1.05f, 0.06f, 0.02f);
        private readonly Spring _lampZ = new Spring(0.95f, 0.06f, 0.02f);
        private readonly Spring _power = new Spring(1.6f, 0.9f, 0.002f);
        private readonly Spring _slice = new Spring(3f, 0.6f, 0.05f);
        private readonly Spring _surge = new Spring(0.7f, 0.9f, 0.005f);
        private Light _boardLight = null!;
        private bool _isLeverHeld;
        private StepLoop _steps = null!;
        private RigView _lamp = null!;
        private LampGlow _glow = null!;
        private Transform _keyLight = null!;
        private Quaternion _keyAim;
        private Light _windowLight = null!;
        private Light? _nightLight;
        private System.Random _random = new System.Random(9);
        private Strike? _strike;

        /// <summary>The bag came down on the scale, with its weight in kilograms.</summary>
        public event Action<float>? Weighed;

        /// <summary>The whole booth felt something. From 0 to 1.</summary>
        public event Action<float, float>? Shaken;

        /// <summary>The stamp has just come down.</summary>
        public event Action<Verdict>? Struck;

        public Outside Outside { get; private set; } = null!;

        /// <summary>The light of the time of day. Null when the booth has no baked light.</summary>
        public Daylight? Daylight { get; private set; }

        public EvidenceTray Tray { get; private set; } = null!;

        public Papers Papers { get; private set; } = null!;

        public PiecePool Pieces { get; private set; } = null!;

        public bool IsStriking => _strike != null;

        /// <summary>Nothing loose is moving, so where things lie can be saved.</summary>
        public bool IsAtRest => Papers.IsStill && Bag.IsStill && _scaleWay.IsStill && _sink.IsStill && !_steps.IsAnythingAwake && _strike == null;

        public BagStand Bag { get; private set; } = null!;

        public PersonAtWindow Person { get; private set; } = null!;

        public BoardWall Board { get; private set; } = null!;

        public static BoothSet Create(Shelf shelf, StepLoop steps, Transform parent)
        {
            var holder = new GameObject("Booth");
            holder.transform.SetParent(parent, false);
            var set = holder.AddComponent<BoothSet>();
            set._shelf = shelf;
            set._steps = steps;
            set.Build();
            return set;
        }

        /// <param name="slice">The middle of the slices to look through in thousandths, or -1 for all.</param>
        public void Show(PassengerView? passenger, ViewState view, bool atOnce)
        {
            Person.Show(passenger, atOnce);
            Bag.Show(passenger, view.Pieces, atOnce);
            Papers.Show(passenger, view.Papers, atOnce);
            ShowScale(passenger);
            ShowPlate(passenger?.Plate, view.Slice);
            _raised = view.Stamp;
            if (atOnce)
            {
                Finish();
            }

            Pose(1f);
        }

        public void Finish()
        {
            EndStrike();
            _scaleWay.Finish();
            SettleOnScale(isQuiet: true);
            _sink.Finish();
            Person.Finish();
            Bag.Finish();
            Papers.Finish();
            Tray.Finish();
            Outside.Finish();
            _lampX.Finish();
            _lampZ.Finish();
            _power.Finish();
            _slice.Finish();
            _needle.Finish();
            _lever.Finish();
            _surge.Finish();
            Find.Finish();
            _glow.Finish();
            Daylight?.Finish();
            foreach (Rattle rattle in _rattles.Values)
            {
                rattle.Hop.Finish();
            }

            Pose(1f);
        }

        public void Shake(float strength) => Shake(strength, 0f);

        /// <summary>
        /// One shock for everything in the booth. The lamp swings, papers jump and loose pieces wake up.
        /// What the rules placed comes back to the same spot.
        /// </summary>
        /// <param name="sideways">Which way the blow went, from -1 for left to 1 for right.</param>
        public void Shake(float strength, float sideways)
        {
            if (Options.ReducedMotion)
            {
                return;
            }

            _lampX.Kick(Between(-90f, 90f) * strength);
            _lampZ.Kick((_random.Next(2) == 0 ? -1f : 1f) * Between(50f, 110f) * strength);
            _needle.Kick(160f * strength);
            _glow.Stir(strength);
            ThrowUp(strength, sideways);
            Shaken?.Invoke(strength, sideways);
        }

        /// <summary>Everything loose on the desk hops, each thing as its weight allows.</summary>
        /// <param name="strength">From 0 to 1, and up to 2 when the Board overloads.</param>
        private void ThrowUp(float strength, float sideways)
        {
            Papers.Nudge(strength, _random);
            Tray.Jolt(strength, _random);
            foreach (KeyValuePair<Verdict, Rattle> stamp in _rattles)
            {
                if (_strike?.Verdict != stamp.Key)
                {
                    stamp.Value.Hop.Kick(0.05f + (Between(0.3f, 0.45f) * strength));
                }
            }

            if (strength > HardBlow)
            {
                Bag.Jolt(strength, sideways, _random);
                Pieces.Wake();
                foreach (Piece piece in Pieces.InUse)
                {
                    piece.Body.linearVelocity += new Vector3(Between(-0.12f, 0.12f), Between(0.3f, 0.7f), Between(-0.12f, 0.12f)) * strength;
                }
            }
        }

        /// <summary>The stamp swings up, comes down on the papers and goes back. The rules have long decided.</summary>
        public void StrikeWith(Verdict verdict)
        {
            EndStrike();
            Transform stamp = _stamps[verdict];
            _rattles[verdict].Hop.Finish();
            _rattles[verdict].Shown = 0f;
            _strike = new Strike(verdict, stamp.localPosition, Papers.StampPlace());
        }

        /// <summary>Throws the lever over once.</summary>
        public void ThrowLever()
        {
            _isLeverHeld = false;
            _lever.Target = LeverRest;
            _lever.Kick(-1500f);
        }

        /// <summary>The hand pulls the lever. It gives way less and less.</summary>
        /// <param name="pull">How far the finger moved down, where 1 is as far as anyone would go.</param>
        /// <returns>True once it is past the notch.</returns>
        public bool PullLeverBy(float pull)
        {
            float give = 1f - Mathf.Exp(-1.9f * Mathf.Max(0f, pull));
            _isLeverHeld = true;
            _lever.JumpTo(Mathf.Lerp(LeverRest, LeverDown, give));
            return _lever.Value <= LeverNotch;
        }

        public void LetLeverGo()
        {
            if (_isLeverHeld)
            {
                _isLeverHeld = false;
                _lever.Target = LeverRest;
                _lever.Kick(1f);
            }
        }

        /// <summary>The day's Duty is made: the light on the Board swells and every flap slaps once.</summary>
        public void DutyReached()
        {
            Board.Slap();
            if (!Options.ReducedMotion && !Options.NoFlash)
            {
                _surge.JumpTo(0.4f);
                _surge.Target = 0f;
            }
        }

        /// <summary>The Board makes far more than it had to: light, sparks in the lamp and a great shock.</summary>
        public void Overload()
        {
            Shake(1f);
            if (!Options.ReducedMotion)
            {
                ThrowUp(OverloadJump, 0f);
            }

            VoxelVolume frame = _shelf.Model("booth_board_frame").Volume;
            float right = (frame.SizeX * Shelf.Voxel) - 0.04f;
            float top = (frame.SizeY * Shelf.Voxel) - 0.03f;
            _glow.Overload(Places.Board + new Vector3(0.04f, top, -0.02f), Places.Board + new Vector3(right, top, -0.02f));
            if (!Options.NoFlash)
            {
                _surge.JumpTo(1f);
                _surge.Target = 0f;
            }
        }

        public bool IsLeverAt(Ray ray) => _leverRig.GetComponentsInChildren<MeshRenderer>().Any(part => part.bounds.IntersectRay(ray));

        /// <summary>The nearest thing under a finger that means something.</summary>
        public Touched WhatIsAt(Ray ray)
        {
            var nearest = new Touched(TouchedKind.Nothing, float.MaxValue);
            if (Bag.TryTap(ray, out Cut cut, out BagItemView? item, out float toBag))
            {
                nearest = new Touched(TouchedKind.Bag, toBag, cut: cut, item: item);
            }

            if (Papers.TryHit(ray, out int document, out float toPaper) && toPaper < nearest.Distance)
            {
                nearest = new Touched(TouchedKind.Paper, toPaper, document: document);
            }

            foreach (KeyValuePair<Verdict, Transform> stamp in _stamps)
            {
                // A finger is wider than the narrowest stamp on the smallest screen.
                Bounds around = stamp.Value.GetComponent<MeshRenderer>().bounds;
                around.Expand(new Vector3(0.03f, 0f, 0f));
                if (around.IntersectRay(ray, out float toStamp) && toStamp < nearest.Distance)
                {
                    nearest = new Touched(TouchedKind.Stamp, toStamp, stamp: stamp.Key);
                }
            }

            // The scale is a foot and a dial on a post. The room between them belongs to the bag.
            Vector3 corner = _scale.transform.position;
            foreach (Bounds part in new[]
            {
                Between(corner, corner + (new Vector3(72f, 12f, 48f) * Shelf.Voxel)),
                Between(corner + (new Vector3(14f, 78f, 34f) * Shelf.Voxel), corner + (new Vector3(58f, 114f, 48f) * Shelf.Voxel)),
            })
            {
                Consider(part, TouchedKind.Scale);
            }

            Consider(_cabinet.Joint("base").GetComponent<MeshRenderer>().bounds, TouchedKind.Cabinet);
            if (Person.Face is { } face)
            {
                Consider(face, TouchedKind.Face);
            }

            return nearest;

            void Consider(Bounds box, TouchedKind kind)
            {
                if (box.IntersectRay(ray, out float distance) && distance < nearest.Distance)
                {
                    nearest = new Touched(kind, distance);
                }
            }
        }

        private void Update()
        {
            float seconds = Time.deltaTime;
            MoveStrike(seconds);
            MoveScale(seconds);
            _lampX.Tick(seconds);
            _lampZ.Tick(seconds);
            _power.Tick(seconds);
            _slice.Tick(seconds);
            _needle.Tick(seconds);
            _lever.Tick(seconds);
            _lever.StopAt(LeverDown, isUpper: false, bounce: 0.1f);
            _lever.StopAt(25f, isUpper: true, bounce: 0.2f);
            _surge.Tick(seconds);
            foreach (Rattle rattle in _rattles.Values)
            {
                rattle.Hop.Tick(seconds);
            }

            _boardLight.intensity = BoothMood.Now.Board * (1f + (_surge.Value * 1.6f));
            Pose(1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        private void Pose(float follow)
        {
            _scale.Joint("needle").TurnTo(new Vector3(0f, 0f, _needle.Value));
            PlaceScale();
            _leverRig.Joint("arm").TurnTo(new Vector3(_lever.Value, 0f, 0f));
            if (_glass != null)
            {
                _glass.Power = _power.Value;
                float lit = _plate == null ? 0f : _power.Value;
                _plateOnDesk.intensity = lit * PlateOnDesk;
                _powerLamp.intensity = lit * PowerLamp;
            }

            // The shade carries its bulb, and the big light sways a little with it, so all shadows move.
            var swing = new Vector3(_lampX.Value, 0f, _lampZ.Value);
            _lamp.Joint("shade").TurnTo(swing);
            _keyLight.localRotation = _keyAim * Quaternion.Euler(swing * 0.22f);
            _cabinet.Joint("dial_upper").TurnTo(new Vector3(0f, 0f, _slice.Value));
            foreach (KeyValuePair<Verdict, Transform> stamp in _stamps)
            {
                if (_strike?.Verdict == stamp.Key)
                {
                    continue;
                }

                Vector3 place = stamp.Value.localPosition;
                float height = PadTop + (_raised == stamp.Key ? 0.05f : 0f);
                Rattle rattle = _rattles[stamp.Key];
                float stands = Mathf.Lerp(place.y - rattle.Shown, height, follow);

                // Adding a hop and taking it away again leaves the last bits different.
                stands = Mathf.Abs(stands - height) < 0.00001f ? height : stands;
                rattle.Shown = rattle.Hop.Height;
                stamp.Value.localPosition = new Vector3(place.x, stands + rattle.Shown, place.z);
            }
        }

        private void ShowScale(PassengerView? passenger)
        {
            _isWeighed = passenger?.Weight != null;
            _scaleWay.Target = _isWeighed ? 1f : 0f;
            if (!_isWeighed)
            {
                _hasSettled = false;
                _sink.Target = 0f;
                _needle.Target = 0f;
                return;
            }

            _kilograms = passenger!.Weight!.Value.Number / 1000f;
            _lean = new Vector2(passenger.Lean!.Side.Value.Number, passenger.Lean.Depth.Value.Number);
        }

        private void MoveScale(float seconds)
        {
            _scaleWay.Tick(seconds);
            _sink.Tick(seconds);
            if (_isWeighed && !_hasSettled && _scaleWay.Value > 0.985f)
            {
                SettleOnScale(isQuiet: false);
            }
        }

        /// <summary>The bag comes down on the plate, and from now on the needle knows its weight.</summary>
        private void SettleOnScale(bool isQuiet)
        {
            if (!_isWeighed || _hasSettled)
            {
                return;
            }

            _hasSettled = true;
            _sink.Target = _kilograms * SinkPerKilogram;
            _needle.Target = -270f * Mathf.Clamp01(_kilograms * 1000f / FullTurnGrams);
            if (!isQuiet)
            {
                _sink.Kick(0.09f);
                Weighed?.Invoke(_kilograms);
                Shake(Mathf.Clamp(_kilograms / 26f, 0.2f, 0.75f));
            }
        }

        private void PlaceScale()
        {
            float way = Mathf.Clamp01(_scaleWay.Value);
            _scale.transform.localPosition = Vector3.Lerp(Places.Scale, Places.Bag - ScaleMiddle, Mathf.SmoothStep(0f, 1f, way * 1.15f));
            float down = Mathf.Clamp(_sink.Value, 0f, 0.03f);
            _scale.Joint("platform").transform.localPosition = _platformRest - new Vector3(0f, down, 0f);

            // The bag is lifted while the scale slides under it. A leaning bag leans in grams, not in guesses.
            float hop = Options.ReducedMotion ? 0f : Mathf.Sin(way * Mathf.PI) * 0.13f;
            float height = (Mathf.Min(1f, way * 3f) * PlateTop) + hop - down;
            Bag.transform.localPosition = Places.Bag + new Vector3(0f, height, 0f);
            Bag.transform.localRotation = _hasSettled
                ? Quaternion.Euler(Lean(_lean.y), 0f, Lean(-_lean.x))
                : Quaternion.identity;
            Bag.Raised = Mathf.Max(0f, height);

            static float Lean(float grams) => Mathf.Clamp(grams * DegreesPerGram, -MostLean, MostLean);
        }

        /// <summary>How much the lit glass throws on its cabinet and the desk. It is the same for every bag.</summary>
        private const float PlateSpill = 0.03f;

        /// <summary>What the lit glass throws on the desk before it, and the little power lamp on the wood beside it.</summary>
        private const float PlateOnDesk = 0.7f;
        private const float PowerLamp = 0.13f;
        private const float LeverRest = 16f;
        private const float LeverDown = -25f;
        private const float LeverNotch = -13f;

        private const float PadTop = 5 * Shelf.Voxel;

        private void ShowPlate(PlateView? plate, int slice)
        {
            if (plate == null)
            {
                _plate = null;
                _glass?.Clear();
                _power.Target = 0.12f;
                _slice.Target = 0f;

                return;
            }

            XRayPlate image = plate.Image;
            if (!ReferenceEquals(image, _plate))
            {
                _glass!.Show(image);
                _power.JumpTo(0.12f);
                _power.Target = 1f;
                _plate = image;
            }

            _slice.Target = slice < 0 ? 0f : 120f - (slice * 0.24f);
            if (slice < 0)
            {
                _glass!.ShowSlices(0, image.Slices);
            }
            else
            {
                int middle = slice * image.Slices / 1000;
                _glass!.ShowSlices(middle - 1, middle + 2);
            }
        }

        private void MakeGlass()
        {
            _glass = XRayGlass.Create(GlassWidth, GlassHeight, Shelf.Voxel, _shelf.Look.XRayMaterial, _cabinet.transform);
            _glass.transform.localPosition = new Vector3(10f, 24f, 9.9f) * Shelf.Voxel;
            _glass.SpillStrength = PlateSpill;

            // Both follow only the power of the glass, so they are the same for every bag.
            _plateOnDesk = AddLamp("Plate on the Desk", Places.Cabinet + new Vector3(0.29f, 0.26f, -0.05f), new Color(0.44f, 0.82f, 0.84f), 0f, 0.9f);
            Narrow(_plateOnDesk, Places.Cabinet + new Vector3(0.29f, 0f, -0.3f), 105f, 10f);
            _powerLamp = AddLamp("Power Lamp", Places.Cabinet + new Vector3(0.68f, 0.14f, -0.13f), new Color(1f, 0.62f, 0.32f), 0f, 0.75f);
        }

        public FindOnDesk Find { get; private set; } = null!;

        public TallySlate Slate { get; private set; } = null!;

        /// <summary>Makes the photographs, for the papers on the desk and for their pages.</summary>
        public Portrait Portraits { get; private set; } = null!;

        private void Build()
        {
            Portraits = new Portrait(_shelf);
            BuildWalls();
            Outside = Outside.Create(_shelf, transform);
            Outside.Rumbled += Shake;
            BuildDesk();
            BuildLight();

            _shelf.Stand("booth_window", transform, Places.Window);

            // Ice in the corners of the half that stays shut.
            VoxelVolume frost = _shelf.Model("booth_frost").Volume;
            _shelf.Put("Frost", frost, 5, Vector3.zero, transform, Places.Window + new Vector3(-0.455f, 0.06f, 0.015f));
            VoxelProp frostRight = _shelf.Put("Frost", frost, 5, Vector3.zero, transform, Places.Window + new Vector3(-0.005f, 0.06f, 0.02f));
            frostRight.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            for (int i = -4; i <= 4; i++)
            {
                _shelf.Stand("booth_rail", transform, Places.Rail + new Vector3(i * 1.2f, 0f, 0f));
            }

            _shelf.Stand("booth_blotter", transform, Places.Blotter);
            _shelf.PutRig("rig.booth_clock", transform, Places.Clock);
            _lamp = _shelf.PutRig("rig.booth_lamp", transform, Places.Lamp);
            _shelf.Stand("booth_tray", transform, Places.Tray);
            _scale = _shelf.PutRig("rig.booth_scale", transform, Places.Scale);
            _platformRest = _scale.Joint("platform").transform.localPosition;
            _cabinet = _shelf.PutRig("rig.booth_xray_cabinet", transform, Places.Cabinet);
            MakeGlass();

            ShowPlate(null, -1);
            _leverRig = _shelf.PutRig("rig.booth_lever", transform, Places.Lever);
            _lever.JumpTo(LeverRest);
            Board = BoardWall.Create(_shelf, transform, Places.Board);
            Pieces = PiecePool.Create(
                QualityPresets.PiecesFor(QualityPresets.Current),
                transform,
                Between(Places.PiecesLow, Places.PiecesHigh),
                _shelf.Palette,
                _shelf.Look.VoxelMaterial,
                _steps,
                transform);
            Bag = BagStand.Create(_shelf, _steps, Pieces, transform, Places.Bag);
            Bag.Hit += Shake;
            Bag.LidDown += () => Shake(0.22f);
            Papers = Papers.Create(_shelf, Portraits, transform);
            BuildLampLight();
            Person = PersonAtWindow.Create(_shelf, transform, Places.Person);

            Find = FindOnDesk.Create(_shelf, transform, Places.Find);
            Slate = TallySlate.Create(_shelf, transform, Places.Slate);
            Tray = EvidenceTray.Create(_shelf, Board, transform, Places.Tray + new Vector3(0f, 2f * Shelf.Voxel, 0f));

            var verdicts = new[] { Verdict.Pass, Verdict.Refuse, Verdict.Detain, Verdict.Settle, Verdict.Seal };
            for (int i = 0; i < verdicts.Length; i++)
            {
                string name = verdicts[i].ToString().ToLowerInvariant();
                var place = Places.FirstStamp + new Vector3(i * Places.StampStep, 0f, 0f);
                _shelf.Stand("booth_pad_" + name, transform, place);
                _stamps.Add(verdicts[i], _shelf.Stand("booth_stamp_" + name, transform, place + new Vector3(0f, PadTop, 0f)).transform);
                _rattles.Add(verdicts[i], new Rattle());
                if (!_shelf.Content.Rules.Desk.IsInUse(verdicts[i]))
                {
                    Cover(_stamps[verdicts[i]]);
                }
            }
        }

        private void OnDestroy()
        {
            Portraits.Dispose();
        }

        /// <summary>A cloth over a stamp that nobody needs yet. It hangs in steps, a little wider at the foot.</summary>
        private void Cover(Transform stamp)
        {
            const int Wide = 26;
            const int High = 32;
            byte cloth = _shelf.Material("lining_linen");
            var cover = new VoxelVolume(Wide, High, Wide);
            for (int y = 0; y < High; y++)
            {
                int inwards = y < 10 ? 0 : y < 20 ? 2 : y < 28 ? 5 : 8;

                // Folds: every fourth column of the skirt lies one voxel deeper.
                for (int x = inwards; x < Wide - inwards; x++)
                {
                    for (int z = inwards; z < Wide - inwards; z++)
                    {
                        bool isEdge = x == inwards || z == inwards || x == Wide - 1 - inwards || z == Wide - 1 - inwards;
                        if (!isEdge || y >= 10 || (x + z) % 4 != 0)
                        {
                            cover[x, y, z] = cloth;
                        }
                    }
                }
            }

            var renderer = stamp.GetComponent<MeshRenderer>();
            renderer.enabled = false;
            Vector3 middle = stamp.InverseTransformPoint(renderer.bounds.center);
            _shelf.Put("Cover", cover, 5, new Vector3(Wide / 2f, 0f, Wide / 2f), stamp, new Vector3(middle.x, 0f, middle.z));
        }

        private void BuildDesk()
        {
            var desk = new GameObject("Desk") { layer = StageLayers.Desk };
            desk.transform.SetParent(transform, false);
            string[] parts = { "booth_desk_left", "booth_desk_middle", "booth_desk_right" };
            for (int i = 0; i < parts.Length; i++)
            {
                VoxelVolume part = _shelf.Model(parts[i]).Volume;
                _shelf.Put(
                    parts[i], part, 5, new Vector3(part.SizeX / 2f, part.SizeY, 0f), desk.transform, new Vector3(Places.DeskMiddle + ((i - 1) * Places.DeskPart), 0f, Places.DeskFront));
            }

            VoxelVolume counter = _shelf.Model("booth_counter").Volume;
            for (int i = 0; i < parts.Length; i++)
            {
                _shelf.Put(
                    "booth_counter",
                    counter,
                    5,
                    new Vector3(counter.SizeX / 2f, counter.SizeY, counter.SizeZ),
                    desk.transform,
                    new Vector3(Places.DeskMiddle + ((i - 1) * Places.DeskPart), 0f, Places.CounterBack));
            }

            // Boards below the desk, so that nobody sees through under it.
            var boards = new VoxelVolume(200, 80, 2);
            boards.Fill(boards.Bounds, _shelf.Material("leather_strap"));
            for (int x = 0; x < boards.SizeX; x += 11)
            {
                boards.Fill(new VoxelBox(x, 0, 0, x + 1, boards.SizeY, 1), VoxelVolume.Air);
            }

            _shelf.Put("Boards", boards, 20, Vector3.zero, desk.transform, new Vector3(Places.DeskMiddle - 2f, -1.62f, Places.DeskFront + 0.06f));

            // The floor. Only the corners of an open phone show a little of it.
            var floor = new VoxelVolume(200, 1, 80);
            floor.Fill(floor.Bounds, _shelf.Material("leather_strap"));
            _shelf.Put("Floor", floor, 50, new Vector3(100f, 1f, 80f), desk.transform, new Vector3(Places.DeskMiddle, -1.62f, Places.WallFront));

            var shape = desk.AddComponent<BoxCollider>();
            shape.size = new Vector3(Places.DeskPart * 3f, 0.28f, Places.CounterBack - Places.DeskFront);
            shape.center = new Vector3(Places.DeskMiddle, -0.14f, (Places.DeskFront + Places.CounterBack) / 2f);
            shape.sharedMaterial = SurfaceFeel.Of("wood");
        }

        private void BuildWalls()
        {
            Rect hole = Places.WindowHole;
            float left = Places.Window.x + hole.xMin;
            float right = Places.Window.x + hole.xMax;
            AddWall(Places.WallLeft, Places.WallLow, left, Places.WallHigh);
            AddWall(right, Places.WallLow, Places.WallRight, Places.WallHigh);
            AddWall(left, Places.Window.y + hole.yMax, right, Places.WallHigh);
            AddWall(left, Places.WallLow, right, Places.Window.y + hole.yMin);
        }

        private void AddWall(float left, float bottom, float right, float top)
        {
            // One volume is not large enough for all of it.
            const float Longest = 250f * WallMillimetres / 1000f;
            if (right - left > Longest + 0.001f)
            {
                AddWall(left, bottom, left + Longest, top);
                AddWall(left + Longest, bottom, right, top);
                return;
            }

            if (top - bottom > Longest + 0.001f)
            {
                AddWall(left, bottom, right, bottom + Longest);
                AddWall(left, bottom + Longest, right, top);
                return;
            }

            int width = Mathf.RoundToInt((right - left) * 1000f / WallMillimetres);
            int height = Mathf.RoundToInt((top - bottom) * 1000f / WallMillimetres);
            const int PlankWidth = 14;
            byte plank = _shelf.Material("painted_pine");
            var wall = new VoxelVolume(width, height, 3);
            int first = Mathf.RoundToInt((left + 10f) * 100f);
            for (int x = 0; x < width; x++)
            {
                bool isGroove = (first + x) % PlankWidth == 0;
                wall.Fill(new VoxelBox(x, 0, isGroove ? 1 : 0, x + 1, height, 3), plank);
            }

            _shelf.Put("Wall", wall, WallMillimetres, Vector3.zero, transform, new Vector3(left, bottom, Places.WallFront));
        }

        private void BuildLight()
        {
            // The look is made for a thing at the origin, and here that is the bag.
            Transform look = _shelf.Look.Apply(transform).transform;
            look.localPosition = Places.Bag;
            _keyLight = look.Find("Lamp");
            BoothMood mood = BoothMood.Now;
            if (mood.KeyFrom is { } from)
            {
                _keyLight.localPosition = from - Places.Bag;
                _keyLight.localRotation = Quaternion.LookRotation(mood.KeyTo - from);
            }

            _keyAim = _keyLight.localRotation;
            RenderSettings.ambientSkyColor *= mood.RoomColour * mood.Room;
            RenderSettings.ambientEquatorColor *= mood.RoomColour * mood.Room;
            RenderSettings.ambientGroundColor *= mood.RoomColour * mood.Room;
            RenderSettings.reflectionIntensity = mood.Shine;
            _windowLight = look.Find("Window").GetComponent<Light>();
            _windowLight.intensity *= mood.Window;
            var key = _keyLight.GetComponent<Light>();
            key.intensity *= mood.Key;
            key.color *= mood.KeyColour;
            key.spotAngle = mood.KeyAngle;
            key.innerSpotAngle = mood.KeyCore;

            _boardLight = AddLamp("Board Light", mood.BoardFrom, Lamplight, mood.Board, 6f);
            if (mood.BoardCone > 0f)
            {
                Narrow(_boardLight, new Vector3(0.92f, 0.97f, 0.28f), mood.BoardCone, mood.BoardCone * 0.5f);
            }

            // From inside through the open window, so that faces can be read, and narrow enough to miss the wall.
            Light face = AddLamp("Face Light", new Vector3(-0.1f, 0.62f, -0.55f), new Color(1f, 0.92f, 0.82f), mood.Face, 2.2f);
            Narrow(face, new Vector3(-0.27f, 0.48f, 0.4f), 44f, 12f);
            if (mood.Night > 0f)
            {
                _nightLight = AddLamp("Night Light", new Vector3(-0.6f, 1.6f, 1.9f), new Color(0.5f, 0.72f, 0.9f), mood.Night, 4.5f);
            }

            // The front of the cabinet, or its dials would be lost in the dark.
            Light cabinet = AddLamp("Cabinet Light", new Vector3(0.67f, 0.9f, -1.3f), Lamplight, mood.Cabinet, 2.6f);
            Narrow(cabinet, new Vector3(1.16f, 0.22f, -0.02f), 34f, 10f);
            AddLamp("Left Light", new Vector3(-0.9f, 0.9f, -0.7f), Lamplight, mood.Left, 2.6f);
        }

        /// <summary>Turns a light into a cone that points at a place.</summary>
        private static void Narrow(Light light, Vector3 at, float angle, float core)
        {
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.LookRotation(at - light.transform.localPosition);
            light.spotAngle = angle;
            light.innerSpotAngle = core;
        }

        private void BuildLampLight()
        {
            Light bulb = AddLamp("Lamp Bulb", Vector3.zero, BoothMood.Now.BulbColour, BoothMood.Now.Bulb, BoothMood.Now.BulbRange);
            bulb.transform.SetParent(_lamp.Joint("shade").transform, false);
            bulb.transform.localPosition = new Vector3(0f, -0.1f, -0.03f);
            if (BoothMood.Now.BulbTo is { } to)
            {
                bulb.type = LightType.Spot;
                bulb.spotAngle = 120f;
                bulb.innerSpotAngle = 50f;
                bulb.transform.rotation = Quaternion.LookRotation(transform.TransformPoint(to) - bulb.transform.position);
            }

            // The metal is thinner than the bake can tell, so the light from below would shine through it.
            BakedLight.SkipLamp(_lamp.Joint("shade").GetComponent<Renderer>());
            Transform shade = _lamp.Joint("shade").transform;
            _glow = LampGlow.Create(
                shade, new Vector3(0f, -0.07f, 0f), 0.055f, 0.17f, 0.2f, new Color(1f, 0.72f, 0.36f) * BoothMood.Now.Glow, transform, _keyLight.GetComponent<Light>(), bulb);
            if (BoothMood.Now.IsBaked)
            {
                Daylight = Daylight.Create(transform, _glow, Outside.Haze, _nightLight);

                // What comes through the window is in there already.
                _windowLight.enabled = Daylight == null;
            }
        }

        private void MoveStrike(float seconds)
        {
            if (_strike == null)
            {
                return;
            }

            Strike strike = _strike;
            bool wasDown = strike.HasHit;
            strike.Seconds += seconds;
            _stamps[strike.Verdict].localPosition = strike.Place;
            _stamps[strike.Verdict].localRotation = Quaternion.Euler(strike.Tilt, 0f, 0f);
            if (strike.HasHit && !wasDown)
            {
                Papers.Mark(InkOf(strike.Verdict));
                Shake(strike.Verdict == Verdict.Settle ? 0.55f : 0.95f, Mathf.Sign(strike.Place.x - strike.Home.x));
                Struck?.Invoke(strike.Verdict);
            }

            if (strike.IsOver)
            {
                EndStrike();
            }
        }

        private void EndStrike()
        {
            if (_strike != null)
            {
                _stamps[_strike.Verdict].localPosition = _strike.Home;
                _stamps[_strike.Verdict].localRotation = Quaternion.identity;
                _strike = null;
            }
        }

        private VoxelVolume InkOf(Verdict verdict)
        {
            byte ink = _shelf.Material(verdict switch
            {
                Verdict.Pass => "book_cloth_verdigris",
                Verdict.Refuse => "enamel_signal_red",
                Verdict.Detain => "painted_wood_blue",
                Verdict.Settle => "cotton_ochre",
                _ => "stone_dark",
            });
            var standing = new VoxelVolume(16, 16, 1);
            Signs.Paint(standing, Signs.Get("stamp_" + verdict.ToString().ToLowerInvariant()), 0, 0, ink);
            var lying = new VoxelVolume(16, 1, 16);
            for (int x = 0; x < 16; x++)
            {
                for (int y = 0; y < 16; y++)
                {
                    lying[x, 0, y] = standing[x, y, 0];
                }
            }

            return lying;
        }

        private float Between(float low, float high) => low + ((high - low) * (float)_random.NextDouble());

        private Light AddLamp(string name, Vector3 place, Color colour, float strength, float range)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = place;
            var lamp = holder.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.intensity = strength;
            lamp.range = range;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        /// <summary>A stamp that hops on its pad, and how much of that its place shows right now.</summary>
        private sealed class Rattle
        {
            public Jump Hop { get; } = new Jump(9.8f, 5f, 0.32f);

            public float Shown { get; set; }
        }

        /// <summary>One blow: up and back, down hard, a moment of rest, and home again.</summary>
        private sealed class Strike
        {
            private const float WindUp = 0.2f;
            private const float Down = 0.07f;
            private const float Rest = 0.2f;
            private const float Back = 0.25f;

            private readonly Vector3 _target;

            public Strike(Verdict verdict, Vector3 home, Vector3 target)
            {
                Verdict = verdict;
                Home = new Vector3(home.x, PadTop, home.z);
                _target = target;
            }

            public Verdict Verdict { get; }

            public Vector3 Home { get; }

            public float Seconds { get; set; }

            public bool HasHit => Seconds >= WindUp + Down;

            public bool IsOver => Seconds >= WindUp + Down + Rest + Back;

            // With less motion it only goes up a little and comes down straight.
            private Vector3 Above => _target + (Options.ReducedMotion ? new Vector3(0f, 0.1f, 0f) : new Vector3(0f, 0.27f, -0.05f));

            public Vector3 Place
            {
                get
                {
                    if (Seconds < WindUp)
                    {
                        float up = Seconds / WindUp;
                        return Vector3.Lerp(Home, Above, 1f - ((1f - up) * (1f - up)));
                    }

                    if (!HasHit)
                    {
                        float fall = (Seconds - WindUp) / Down;
                        return Vector3.Lerp(Above, _target, fall * fall);
                    }

                    return Vector3.Lerp(_target, Home, Mathf.SmoothStep(0f, 1f, (Seconds - WindUp - Down - Rest) / Back));
                }
            }

            public float Tilt => HasHit || Options.ReducedMotion ? 0f : -24f * Mathf.Clamp01(Seconds / WindUp) * (Seconds < WindUp ? 1f : 1f - ((Seconds - WindUp) / Down));
        }

        private static Bounds Between(Vector3 low, Vector3 high)
        {
            var box = new Bounds();
            box.SetMinMax(low, high);
            return box;
        }
    }
}
