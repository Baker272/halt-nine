#nullable enable
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Rigs;
using HaltNine.Voxel.XRay;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The room: walls, window, desk and everything that always stands there. The origin is on the
    /// desk top. X runs right, Z away from the player.
    /// </summary>
    internal sealed class BoothSet : MonoBehaviour
    {
        public static readonly Vector3 BagPlace = new Vector3(0.3f, 0f, 0.05f);

        private const float WallFront = 0.33f;
        private const int WallMillimetres = 10;
        private const int GlassWidth = 96;
        private const int GlassHeight = 74;
        private const float DeskFront = -0.42f;
        private const float FullTurnGrams = 25000f;

        private static readonly Color Lamplight = new Color(1f, 0.8f, 0.6f);

        private static readonly Vector3 CabinetCorner = new Vector3(0.86f, 0f, -0.02f);

        private readonly Spring _needle = new Spring(1.4f, 0.22f, 0.05f);
        private readonly Spring _lever = new Spring(4.5f, 0.35f, 0.05f);
        private readonly Dictionary<Verdict, Transform> _stamps = new Dictionary<Verdict, Transform>();
        private Shelf _shelf = null!;
        private RigView _scale = null!;
        private RigView _cabinet = null!;
        private RigView _leverRig = null!;
        private XRayGlass? _glass;
        private float _glassVoxels;
        private XRayPlate? _plate;
        private Verdict? _raised;

        public BagStand Bag { get; private set; } = null!;

        public PersonAtWindow Person { get; private set; } = null!;

        public BoardWall Board { get; private set; } = null!;

        public static BoothSet Create(Shelf shelf, Transform parent)
        {
            var holder = new GameObject("Booth");
            holder.transform.SetParent(parent, false);
            var set = holder.AddComponent<BoothSet>();
            set._shelf = shelf;
            set.Build();
            return set;
        }

        /// <summary>The box each shot has to show. Wide screens show more of the room.</summary>
        public static (Bounds Box, float Pitch) FrameOf(Shot shot, bool isWide) => shot switch
        {
            Shot.Bag => (Between(new Vector3(-0.02f, 0f, -0.33f), new Vector3(0.62f, 0.36f, 0.1f)), 30f),
            Shot.Plate => (Between(new Vector3(0.84f, 0f, -0.04f), new Vector3(1.58f, 0.56f, 0f)), 6f),
            Shot.Board => isWide
                ? (Between(new Vector3(0.05f, -0.02f, 0f), new Vector3(1.95f, 1.44f, 0.3f)), 3f)
                : (Between(new Vector3(0.47f, 0.57f, 0.2f), new Vector3(1.54f, 1.44f, 0.3f)), 2f),
            _ => isWide
                ? (Between(new Vector3(-1.05f, -0.08f, -0.3f), new Vector3(1.55f, 1.1f, 0.3f)), 13f)
                : (Between(new Vector3(-0.5f, -0.02f, -0.05f), new Vector3(0.58f, 0.8f, 0.3f)), 13f),
        };

        /// <param name="slice">The middle of the slices to look through in thousandths, or -1 for all.</param>
        public void Show(PassengerView? passenger, Verdict? raisedStamp, int slice, bool atOnce)
        {
            Person.Show(passenger, atOnce);
            Bag.Show(passenger, atOnce);
            _needle.Target = passenger?.Weight is { } weight ? -270f * Mathf.Clamp01(weight.Value.Number / FullTurnGrams) : 0f;
            ShowPlate(passenger?.Plate, slice);
            _raised = raisedStamp;
            if (atOnce)
            {
                Finish();
            }

            Pose(1f);
        }

        public void Finish()
        {
            Person.Finish();
            Bag.Finish();
            _needle.Finish();
            _lever.Finish();
            Pose(1f);
        }

        /// <summary>Throws the lever over once.</summary>
        public void ThrowLever() => _lever.Kick(-1400f);

        public bool IsLeverAt(Ray ray) => _leverRig.GetComponentsInChildren<MeshRenderer>().Any(part => part.bounds.IntersectRay(ray));

        public bool IsScaleAt(Ray ray) => _scale.GetComponentsInChildren<MeshRenderer>().Any(part => part.bounds.IntersectRay(ray));

        public bool IsCabinetAt(Ray ray) => _cabinet.Joint("base").GetComponent<MeshRenderer>().bounds.IntersectRay(ray);

        public bool TryTapStamp(Ray ray, out Verdict verdict)
        {
            foreach (KeyValuePair<Verdict, Transform> stamp in _stamps)
            {
                if (stamp.Value.GetComponent<MeshRenderer>().bounds.IntersectRay(ray))
                {
                    verdict = stamp.Key;
                    return true;
                }
            }

            verdict = default;
            return false;
        }

        private void Update()
        {
            _needle.Tick(Time.deltaTime);
            _lever.Tick(Time.deltaTime);
            _lever.StopAt(-25f, isUpper: false, bounce: 0.1f);
            Pose(1f - Mathf.Exp(-14f * Time.deltaTime));
        }

        private void Pose(float follow)
        {
            _scale.Joint("needle").TurnTo(new Vector3(0f, 0f, _needle.Value));
            _leverRig.Joint("arm").TurnTo(new Vector3(_lever.Value, 0f, 0f));
            foreach (KeyValuePair<Verdict, Transform> stamp in _stamps)
            {
                Vector3 place = stamp.Value.localPosition;
                float height = PadTop + (_raised == stamp.Key ? 0.05f : 0f);
                stamp.Value.localPosition = new Vector3(place.x, Mathf.Lerp(place.y, height, follow), place.z);
            }
        }

        private const float PadTop = 5 * Shelf.Voxel;

        private void ShowPlate(PlateView? plate, int slice)
        {
            if (plate == null)
            {
                _plate = null;
                if (_glass != null)
                {
                    _glass.Clear();
                    _glass.Power = 0.12f;
                }

                return;
            }

            XRayPlate image = plate.Image;
            if (!ReferenceEquals(image, _plate))
            {
                // A long case is wider than the glass, so its picture is drawn a little smaller.
                MakeGlass(Mathf.Max(1f, Mathf.Max((float)image.Width / GlassWidth, (float)image.Height / GlassHeight)));
                _glass!.Show(image);
                _glass.Power = 1f;
                _plate = image;
            }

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

        private void MakeGlass(float voxels)
        {
            if (_glass != null && _glassVoxels == voxels)
            {
                return;
            }

            if (_glass != null)
            {
                Destroy(_glass.gameObject);
            }

            _glassVoxels = voxels;
            _glass = XRayGlass.Create(
                Mathf.CeilToInt(GlassWidth * voxels), Mathf.CeilToInt(GlassHeight * voxels), Shelf.Voxel / voxels, _shelf.Look.XRayMaterial, _cabinet.transform);
            _glass.transform.localPosition = new Vector3(10f, 24f, 9.9f) * Shelf.Voxel;
        }

        private void Build()
        {
            BuildWalls();
            BuildStation();
            BuildDesk();
            BuildLight();

            _shelf.Stand("booth_window", transform, new Vector3(-0.5f, 0.06f, 0.335f));
            _shelf.PutRig("rig.booth_clock", transform, new Vector3(0.13f, 0.66f, 0.28f));
            _shelf.PutRig("rig.booth_lamp", transform, new Vector3(0.62f, 0f, 0.13f));
            _shelf.Stand("booth_tray", transform, new Vector3(0.93f, 0f, -0.26f));
            _scale = _shelf.PutRig("rig.booth_scale", transform, new Vector3(-0.98f, 0f, 0f));
            _cabinet = _shelf.PutRig("rig.booth_xray_cabinet", transform, CabinetCorner);
            MakeGlass(1f);
            ShowPlate(null, -1);
            _leverRig = _shelf.PutRig("rig.booth_lever", transform, new Vector3(1.68f, 0f, 0f));
            Board = BoardWall.Create(_shelf, transform, new Vector3(0.5f, 0.6f, 0.26f));
            Bag = BagStand.Create(_shelf, transform, BagPlace);
            Person = PersonAtWindow.Create(_shelf, transform, new Vector3(-0.26f, 0f, 0.5f));

            var verdicts = new[] { Verdict.Pass, Verdict.Refuse, Verdict.Detain, Verdict.Settle, Verdict.Seal };
            for (int i = 0; i < verdicts.Length; i++)
            {
                string name = verdicts[i].ToString().ToLowerInvariant();
                var place = new Vector3(-0.95f + (i * 0.18f), 0f, -0.26f);
                _shelf.Stand("booth_pad_" + name, transform, place);
                _stamps.Add(verdicts[i], _shelf.Stand("booth_stamp_" + name, transform, place + new Vector3(0f, PadTop, 0f)).transform);
            }
        }

        private void BuildDesk()
        {
            VoxelVolume counter = _shelf.Model("booth_counter").Volume;
            var size = new Vector3(counter.SizeX, counter.SizeY, counter.SizeZ) * Shelf.Voxel;
            var pivot = new Vector3(counter.SizeX / 2f, counter.SizeY, 0f);
            Mesh mesh = VoxelMeshBuilder.Build(counter, _shelf.Palette, Shelf.Voxel, pivot);
            var desk = new GameObject("Desk") { layer = StageLayers.Desk };
            desk.transform.SetParent(transform, false);
            for (int row = 0; row < 3; row++)
            {
                for (int column = -1; column <= 1; column++)
                {
                    var part = new GameObject("Counter", typeof(MeshFilter), typeof(MeshRenderer));
                    part.transform.SetParent(desk.transform, false);
                    part.transform.localPosition = new Vector3(0.45f + (column * size.x), 0f, DeskFront + (row * size.z));
                    part.GetComponent<MeshFilter>().sharedMesh = mesh;
                    part.GetComponent<MeshRenderer>().sharedMaterial = _shelf.Look.VoxelMaterial;
                }
            }

            // Boards below the desk, so that nobody sees through under it.
            var boards = new VoxelVolume(200, 80, 2);
            boards.Fill(boards.Bounds, _shelf.Material("leather_strap"));
            for (int x = 0; x < boards.SizeX; x += 11)
            {
                boards.Fill(new VoxelBox(x, 0, 0, x + 1, boards.SizeY, 1), VoxelVolume.Air);
            }

            _shelf.Put("Boards", boards, 20, Vector3.zero, desk.transform, new Vector3(-1.6f, -1.62f, DeskFront + 0.06f));

            var shape = desk.AddComponent<BoxCollider>();
            shape.size = new Vector3(size.x * 3f, size.y, size.z * 3f);
            shape.center = new Vector3(0.45f, -size.y / 2f, DeskFront + (size.z * 1.5f));
            shape.sharedMaterial = SurfaceFeel.Of("wood");
        }

        private void BuildWalls()
        {
            AddWall(-1.9f, -0.3f, 94, 200);
            AddWall(-0.04f, -0.3f, 224, 200);
            AddWall(-0.96f, 0.82f, 92, 88);
            AddWall(-0.96f, -0.3f, 92, 39);
        }

        private void AddWall(float left, float bottom, int width, int height)
        {
            const int PlankWidth = 14;
            byte plank = _shelf.Material("leather_pine");
            var wall = new VoxelVolume(width, height, 3);
            int first = Mathf.RoundToInt((left + 10f) * 100f);
            for (int x = 0; x < width; x++)
            {
                bool isGroove = (first + x) % PlankWidth == 0;
                wall.Fill(new VoxelBox(x, 0, isGroove ? 1 : 0, x + 1, height, 3), plank);
            }

            _shelf.Put("Wall", wall, WallMillimetres, Vector3.zero, transform, new Vector3(left, bottom, WallFront));
        }

        /// <summary>What can be seen through the window: the other platform at night, with a few lit panes and snow on its edge.</summary>
        private void BuildStation()
        {
            byte stone = _shelf.Material("stone_dark");
            byte glow = _shelf.Material("lamp_glass");
            byte snow = _shelf.Material("snow");
            var house = new VoxelVolume(120, 60, 4);
            house.Fill(new VoxelBox(0, 0, 1, 120, 52, 4), stone);
            house.Fill(new VoxelBox(0, 50, 0, 120, 53, 4), snow);
            for (int x = 6; x < 114; x += 18)
            {
                for (int pane = 0; pane < 4; pane++)
                {
                    int left = x + (pane % 2 * 5);
                    int low = 26 + (pane / 2 * 7);
                    house.Fill(new VoxelBox(left, low, 0, left + 4, low + 6, 1), glow);
                }
            }

            house.Fill(new VoxelBox(0, 0, 0, 120, 6, 4), snow);
            _shelf.Put("Platform", house, 40, Vector3.zero, transform, new Vector3(-3.6f, -0.7f, 4.4f));
        }

        private void BuildLight()
        {
            // The look is made for a thing at the origin, and here that is the bag.
            _shelf.Look.Apply(transform).transform.localPosition = BagPlace;
            AddLamp("Lamp Bulb", new Vector3(0.64f, 0.17f, 0.12f), Lamplight, 0.3f, 0.9f);
            AddLamp("Board Light", new Vector3(1f, 1.5f, -1f), Lamplight, 1.5f, 4f);
            AddLamp("Face Light", new Vector3(0.02f, 0.62f, 0f), Lamplight, 0.42f, 1.6f);
            AddLamp("Left Light", new Vector3(-0.9f, 0.9f, -0.7f), Lamplight, 0.9f, 2.6f);
        }

        private void AddLamp(string name, Vector3 place, Color colour, float strength, float range)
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
        }

        private static Bounds Between(Vector3 low, Vector3 high)
        {
            var box = new Bounds();
            box.SetMinMax(low, high);
            return box;
        }
    }
}
