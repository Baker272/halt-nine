#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Content;
using Halt.Core.Voxels;
using HaltNine.Stage;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using HaltNine.Voxel.Meshing;
using HaltNine.Voxel.Rigs;
using HaltNine.Voxel.XRay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HaltNine.Lab
{
    /// <summary>
    /// A bench for the voxel package, not part of the game. It first measures frame times with a
    /// still desk and with falling pieces. After that, tap the bag to cut it, drag over the plate to
    /// look through its slices, tap the lever or the passenger to move them, and tap the sign to go on.
    /// </summary>
    public sealed class VoxelLab : MonoBehaviour
    {
        private const float Metres = 0.005f;
        private const float StationWidth = 4f;
        private const float MeasureSeconds = 6f;
        private const int Stations = 3;
        private const int SignColumns = 20;
        private const float LetterMetres = 0.006f;

        private static readonly Vector3 DeskSize = new Vector3(1.2f, 0.28f, 0.24f);

        [SerializeField] private BoothLook look = null!;
        [SerializeField] private Camera labCamera = null!;

        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private readonly string[] _lines = { "", "", "" };
        private readonly FrameMeter _meter = new FrameMeter();
        private GameContent _content = null!;
        private VoxelPalette _palette = null!;
        private Transform _light = null!;
        private StepLoop _steps = null!;
        private PiecePool _pieces = null!;
        private VoxelProp _bag = null!;
        private XRayGlass _glass = null!;
        private XRayPlate _plate = null!;
        private RigView _person = null!;
        private RigView _lever = null!;
        private MeshFilter _sign = null!;
        private Vector2Int _framedFor;
        private Vector2 _pressedAt;
        private float _leverSpeed;
        private float _leverAngle;
        private float _wave;
        private int _station;
        private int _cuts;
        private byte _letterId;
        private bool _isMeasuring = true;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _content = LoadedContent.Load();
            _palette = new VoxelPalette(_content.Rules.Materials);
            _letterId = _content.Rules.Materials.ByKey("paper").Id;
            _light = look.Apply(transform).transform;
            _steps = gameObject.AddComponent<StepLoop>();
            for (int station = 0; station < Stations; station++)
            {
                AddDesk(station);
            }

            _pieces = PiecePool.Create(
                QualityPresets.PiecesFor(QualityPresets.Current),
                transform,
                new Bounds(new Vector3(0f, -DeskSize.y / 2f, 0f), DeskSize),
                _palette,
                look.VoxelMaterial,
                _steps,
                transform);
            AddBag();
            AddPlate();
            AddRigs();
            AddSign();
        }

        /// <summary>Measures on every new screen size, so unfolding the phone measures the inner screen too.</summary>
        private IEnumerator Start()
        {
            var measured = new HashSet<Vector2Int>();
            while (true)
            {
                var size = new Vector2Int(Screen.width, Screen.height);
                if (measured.Add(size))
                {
                    _isMeasuring = true;
                    _station = 0;
                    _framedFor = default;
                    WriteSign("MEASURING", "", "");
                    yield return new WaitForSecondsRealtime(3f);
                    yield return Measure(size, falling: false);
                    yield return Measure(size, falling: true);
                    yield return new WaitForSecondsRealtime(2f);

                    // Phones put this in the app's own folder by themselves. Computers do not.
                    string picture = $"lab-{size.x}x{size.y}.png";
                    ScreenCapture.CaptureScreenshot(
                        Application.isMobilePlatform ? picture : Path.Combine(Application.persistentDataPath, picture));
                    yield return null;
                    _isMeasuring = false;
                    PutNewBag();
                    WriteSign("TAP THE BAG", "TAP HERE TO GO ON", "");
                }

                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private void Update()
        {
            FrameCamera();
            MoveRigs();
            if (_meter.Tick(Time.unscaledDeltaTime) && !_isMeasuring)
            {
                WriteSign(_lines[0], _lines[1], "FPS " + _meter.LastSecond);
            }

            Pointer? pointer = Pointer.current;
            if (_isMeasuring || pointer == null)
            {
                return;
            }

            Vector2 at = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _pressedAt = at;
            }

            Ray ray = labCamera.ScreenPointToRay(at);
            if (_station == 1 && pointer.press.isPressed && _glass.TryHit(ray, out int x, out _))
            {
                int middle = x * _plate.Slices / _plate.Width;
                _glass.ShowSlices(middle - 2, middle + 2);
            }

            if (pointer.press.wasReleasedThisFrame && (at - _pressedAt).magnitude < Screen.height * 0.02f)
            {
                Tap(ray, at);
            }
        }

        private void OnDestroy() => _palette.Dispose();

        internal void Tap(Ray ray, Vector2 at)
        {
            if (at.y < Screen.height * 0.22f)
            {
                _station = (_station + 1) % Stations;
                _framedFor = default;
                string[] hints = { "TAP THE BAG", "DRAG OVER THE PLATE", "TAP THE LEVER" };
                WriteSign(hints[_station], _lines[1], _lines[2]);
                if (_station == 0)
                {
                    PutNewBag();
                }
                else
                {
                    _glass.ShowSlices(0, _plate.Slices);
                }
            }
            else if (_station == 0 && VoxelTap.TryHit(_bag, ray, out Vector3Int voxel, out FaceDirection side))
            {
                int axis = (int)side / 2;
                CutBag(side, axis == 0 ? voxel.z : voxel.x, axis == 1 ? voxel.z : voxel.y);
            }
            else if (_station == 2)
            {
                if (ray.GetPoint(3f).x > StationX(2) + 0.1f)
                {
                    _leverSpeed = -900f;
                }
                else
                {
                    _wave = 2f;
                }
            }
        }

        private void CutBag(FaceDirection side, int u, int v)
        {
            VoxelBox removed = Cutter.Find(_bag.Volume, _content.Rules.Materials, side, u, v);
            if (removed.IsEmpty)
            {
                return;
            }

            VoxelVolume taken = _bag.Volume.CopyOf(removed);
            VoxelVolume after = _bag.Volume.Clone();
            after.Fill(removed, VoxelVolume.Air);
            _pieces.Throw(_bag, taken, removed, side, ++_cuts);
            _bag.Change(after, removed);
        }

        /// <summary>Counts every frame for a few seconds. With falling pieces, new cuts keep at least 48 of them moving.</summary>
        private IEnumerator Measure(Vector2Int size, bool falling)
        {
            var frames = new List<float>();
            var cpu = new List<double>();
            var gpu = new List<double>();
            float until = Time.realtimeSinceStartup + MeasureSeconds;
            float nextCut = 0f;
            int cut = 0;
            int mostMoving = 0;
            while (Time.realtimeSinceStartup < until)
            {
                if (falling && Time.realtimeSinceStartup > nextCut)
                {
                    nextCut = Time.realtimeSinceStartup + 0.12f;
                    if (cut % 10 == 0)
                    {
                        PutNewBag(keepPieces: true);
                    }

                    CutBag(FaceDirection.Toward, 10 + (cut % 5 * 19), cut / 5 % 2 == 0 ? 42 : 20);
                    cut++;
                }

                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000f);
                mostMoving = Mathf.Max(mostMoving, _pieces.InUse.Count(p => !p.Body.IsSleeping()));
                if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
                {
                    cpu.Add(_timing[0].cpuMainThreadFrameTime);
                    gpu.Add(_timing[0].gpuFrameTime);
                }
            }

            frames.Sort();
            cpu.Sort();
            gpu.Sort();
            string report = string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "MEASURED {6} at {7} x {8}, {9}: frame middle {0:0.0} ms, slowest in a hundred {1:0.0} ms; main thread middle {2:0.0} ms, slowest in a hundred {3:0.0} ms; graphics middle {4:0.0} ms; most pieces moving {5}",
                At(frames, 0.5f),
                At(frames, 0.99f),
                At(cpu, 0.5f),
                At(cpu, 0.99f),
                At(gpu, 0.5f),
                mostMoving,
                QualityPresets.Names[(int)QualityPresets.Current],
                size.x,
                size.y,
                falling ? "pieces falling" : "still desk");
            Debug.Log(report);
            File.AppendAllText(Path.Combine(Application.persistentDataPath, "lab.txt"), report + "\n");
        }

        private static T At<T>(List<T> sorted, float part) => sorted.Count == 0 ? default! : sorted[(int)((sorted.Count - 1) * part)];

        private static float StationX(int station) => station * StationWidth;

        private void AddDesk(int station)
        {
            VoxelVolume counter = Model("booth_counter").Volume;
            var place = new Vector3(StationX(station), 0f, 0f);
            VoxelProp desk = VoxelProp.Create(
                "Desk", counter, 5, new Vector3(counter.SizeX / 2f, counter.SizeY, counter.SizeZ / 2f), _palette, look.VoxelMaterial, transform);
            desk.transform.localPosition = place;
            desk.gameObject.layer = StageLayers.Desk;
            var shape = desk.gameObject.AddComponent<BoxCollider>();
            shape.center = new Vector3(0f, -DeskSize.y / 2f, 0f);
            shape.size = DeskSize;
            shape.sharedMaterial = SurfaceFeel.Of("wood");
        }

        private void AddBag()
        {
            VoxelVolume packed = PackedBag();
            var pivot = new Vector3(packed.SizeX / 2f, 0f, packed.SizeZ / 2f);
            _bag = VoxelProp.Create("Bag", packed, 5, pivot, _palette, look.VoxelMaterial, transform);
            _bag.transform.localPosition = new Vector3(0f, 0f, 0.03f);
            _bag.gameObject.layer = StageLayers.Bag;
            Rigidbody body = VoxelBody.Add(
                _bag.gameObject, packed, Balance.Of(packed, _content.Rules.Materials), VoxelBody.MostBagBoxes, 5, pivot, "leather");
            _steps.Add(body);
        }

        private void PutNewBag(bool keepPieces = false)
        {
            VoxelVolume packed = PackedBag();
            _bag.Change(packed, packed.Bounds);
            if (!keepPieces)
            {
                _pieces.Clear();
            }
        }

        private void AddPlate()
        {
            RigView cabinet = RigView.Create(Rig("booth_xray_cabinet"), _palette, look.VoxelMaterial, transform);
            cabinet.transform.localPosition = new Vector3(StationX(1) - 0.35f, 0f, -0.08f);
            _glass = XRayGlass.Create(96, 74, Metres, look.XRayMaterial, cabinet.transform);
            _glass.transform.localPosition = new Vector3(10f, 24f, 9.9f) * Metres;
            _plate = new XRayPlate(PackedBag(), _content.Rules.Materials);
            _glass.Show(_plate);
        }

        private void AddRigs()
        {
            _person = RigView.Create(Rig("porter"), _palette, look.VoxelMaterial, transform);
            _person.transform.localPosition = new Vector3(StationX(2) - 0.5f, -0.82f, 0.32f);
            _person.Hang(Rig("face").Parts.Single(p => p.Name == "flat_cap"), "head");
            _lever = RigView.Create(Rig("booth_lever"), _palette, look.VoxelMaterial, transform);
            _lever.transform.localPosition = new Vector3(StationX(2) + 0.3f, 0f, -0.1f);
        }

        private void AddSign()
        {
            var holder = new GameObject("Sign", typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(transform, false);
            holder.GetComponent<MeshRenderer>().sharedMaterial = look.VoxelMaterial;
            _sign = holder.GetComponent<MeshFilter>();
        }

        private void WriteSign(string first, string second, string third)
        {
            _lines[0] = first;
            _lines[1] = second;
            _lines[2] = third;
            if (_sign.sharedMesh != null)
            {
                Destroy(_sign.sharedMesh);
            }

            VoxelVolume letters = PixelLettering.Build(_lines, SignColumns, _letterId);
            _sign.sharedMesh = VoxelMeshBuilder.Build(letters, _palette, LetterMetres, new Vector3(letters.SizeX / 2f, letters.SizeY, 0f));
        }

        private void MoveRigs()
        {
            // The lever is a spring that pulls back to rest. The passenger looks around and waves.
            float seconds = Mathf.Min(Time.deltaTime, 1f / 30f);
            _leverSpeed += ((-_leverAngle * 220f) - (_leverSpeed * 9f)) * seconds;
            _leverAngle = Mathf.Clamp(_leverAngle + (_leverSpeed * seconds), -25f, 25f);
            _lever.Joint("arm").TurnTo(new Vector3(_leverAngle, 0f, 0f));

            _wave = Mathf.Max(0f, _wave - seconds);
            float raise = Mathf.Clamp01(Mathf.Min(_wave, 2f - _wave) * 4f);
            float time = Time.time;
            _person.Joint("head").TurnTo(new Vector3(Mathf.Sin(time * 0.9f) * 3f, Mathf.Sin(time * 0.5f) * 22f, Mathf.Sin(time * 0.7f) * 2f));
            _person.Joint("torso").TurnTo(new Vector3(Mathf.Sin(time * 1.3f), 0f, Mathf.Sin(time * 0.6f) * 1.5f));
            _person.Joint("arm_left").TurnTo(new Vector3(raise * 75f, 0f, -raise * (12f + (Mathf.Sin(time * 14f) * 12f))));
        }

        /// <summary>Fits the desk of this station and the sign below it into any screen shape.</summary>
        private void FrameCamera()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen == _framedFor || screen.x == 0 || screen.y == 0)
            {
                return;
            }

            _framedFor = screen;
            _light.localPosition = new Vector3(StationX(_station), 0f, 0f);
            float half = _station == 0 ? 0.33f : _station == 1 ? 0.4f : 0.66f;
            float top = _station == 0 ? 0.36f : _station == 1 ? 0.58f : 0.95f;
            const float Bottom = -0.42f;
            float tan = Mathf.Tan(labCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float distance = Mathf.Max((top - Bottom) / 2f / tan, half * screen.y / screen.x / tan) + 0.2f;
            var middle = new Vector3(StationX(_station), (top + Bottom) / 2f, 0f);
            Quaternion angle = Quaternion.Euler(12f, 0f, 0f);
            labCamera.transform.SetPositionAndRotation(middle - (angle * Vector3.forward * distance), angle);
            _sign.transform.localPosition = new Vector3(StationX(_station), -0.12f, -0.2f);
        }

        private ModelDefinition Model(string id) => _content.Rules.Models.Single(m => m.Id == "model." + id);

        private RigDefinition Rig(string id) => _content.Rigs.Single(r => r.Id == "rig." + id);

        private VoxelVolume PackedBag()
        {
            VoxelVolume bag = Model("suitcase_oxblood").Volume.Clone();
            bag.Place(Model("folded_shirt").Volume, 8, 11, 8);
            bag.Place(Model("book").Volume, 58, 11, 9);
            bag.Place(Model("tinned_peaches").Volume, 74, 34, 10);
            bag.Place(Model("service_pistol").Volume, 22, 20, 3);
            return bag;
        }
    }
}
