#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Rules;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using UnityEngine;

namespace HaltNine.Stage
{
    /// <summary>
    /// The first build: one turning suitcase under a lamp, and a plate that shows whether this
    /// device passes the Gate 0 checks. The time on the plate starts again if folding restarts the app.
    /// </summary>
    public sealed class SuitcaseStage : MonoBehaviour
    {
        private const string SuitcaseId = "model.suitcase_oxblood";
        private const string LetterMaterial = "brass";
        private const string PlateMaterial = "stone_dark";
        private const int PlateColumns = 16;
        private const float LetterMetres = 0.0055f;
        private const float TurnDegreesPerSecond = 24f;
        private const float SettleSeconds = 3f;

        [SerializeField] private Material voxelMaterial = null!;
        [SerializeField] private Camera stageCamera = null!;

        private readonly FrameMeter _meter = new FrameMeter();
        private readonly string[] _lines = new string[5];
        private GameRules _rules = null!;
        private VoxelPalette _palette = null!;
        private Transform _suitcase = null!;
        private MeshFilter _letters = null!;
        private Bounds _view;
        private Vector2Int _framedFor;
        private bool _sameRun;
        private bool _savesWork;
        private bool _settled;
        private byte _letterId;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            _rules = LoadedContent.Load().Rules;
            _palette = new VoxelPalette(_rules.Materials);
            _letterId = IdOf(LetterMaterial);
            _sameRun = DeviceChecks.PlaysTheSameRun();
            _savesWork = DeviceChecks.SavesSurviveStorage(_rules);
            BuildSuitcase();
            BuildPlate();
            WritePlate();
        }

        private void Update()
        {
            _suitcase.Rotate(0f, TurnDegreesPerSecond * Time.deltaTime, 0f, Space.World);
            FrameCamera();

            // Loading makes the first seconds slow, which says nothing about the scene.
            if (!_settled && Time.realtimeSinceStartup > SettleSeconds)
            {
                _settled = true;
                _meter.Reset();
            }

            if (_meter.Tick(Time.unscaledDeltaTime))
            {
                WritePlate();
            }
        }

        private void OnDestroy() => _palette.Dispose();

        private void BuildSuitcase()
        {
            ModelDefinition model = _rules.Models.Single(m => m.Id == SuitcaseId);
            VoxelVolume volume = model.Volume;
            float voxelMetres = model.VoxelMillimetres / 1000f;
            var pivot = new Vector3(volume.SizeX / 2f, 0f, volume.SizeZ / 2f);
            _suitcase = Create("Suitcase", volume, voxelMetres, pivot).transform;

            float reach = new Vector2(volume.SizeX, volume.SizeZ).magnitude * voxelMetres;
            float height = volume.SizeY * voxelMetres;
            _view = new Bounds(new Vector3(0f, height / 2f, 0f), new Vector3(reach, height, reach));
        }

        private void BuildPlate()
        {
            VoxelVolume letters = PixelLettering.Build(new[] { "", "", "", "", "" }, PlateColumns, _letterId);
            var back = new VoxelVolume(letters.SizeX + 5, letters.SizeY + 3, 4);
            byte plateId = IdOf(PlateMaterial);
            for (int x = 0; x < back.SizeX; x++)
            {
                for (int y = 0; y < back.SizeY; y++)
                {
                    bool edge = x == 0 || y == 0 || x == back.SizeX - 1 || y == back.SizeY - 1;
                    for (int z = 0; z < back.SizeZ; z++)
                    {
                        back[x, y, z] = edge ? _letterId : plateId;
                    }
                }
            }

            GameObject plate = Create("Plate", back, LetterMetres, new Vector3(back.SizeX / 2f, back.SizeY, 0f));
            plate.transform.localPosition = new Vector3(0f, -0.03f, -0.2f);

            var letterObject = new GameObject("Letters", typeof(MeshFilter), typeof(MeshRenderer));
            letterObject.transform.SetParent(plate.transform, false);
            letterObject.transform.localPosition = new Vector3(LetterMetres, -2f * LetterMetres, -LetterMetres);
            letterObject.GetComponent<MeshRenderer>().sharedMaterial = voxelMaterial;
            _letters = letterObject.GetComponent<MeshFilter>();
            _view.Encapsulate(new Vector3(0f, -0.03f - (back.SizeY * LetterMetres), -0.2f));
        }

        private void WritePlate()
        {
            TimeSpan running = TimeSpan.FromSeconds(Time.realtimeSinceStartup);
            _lines[0] = "HALT NINE " + Application.version;
            _lines[1] = "FPS " + _meter.LastSecond + (_settled && _meter.SlowestSecond != int.MaxValue ? " LOW " + _meter.SlowestSecond : "");
            _lines[2] = "SAME RUN " + (_sameRun ? "YES" : "NO");
            _lines[3] = "SAVES " + (_savesWork ? "YES" : "NO");
            _lines[4] = $"{NameOf(FoldState.Current)} {(int)running.TotalMinutes:00}:{running.Seconds:00}";

            if (_letters.sharedMesh != null)
            {
                Destroy(_letters.sharedMesh);
            }

            VoxelVolume letters = PixelLettering.Build(_lines, PlateColumns, _letterId);
            _letters.sharedMesh = VoxelMeshBuilder.Build(
                letters, _palette, LetterMetres, new Vector3(letters.SizeX / 2f, letters.SizeY, 0f));
        }

        private static string NameOf(FoldPosture posture) => posture switch
        {
            FoldPosture.Flat => "OPEN",
            FoldPosture.HalfOpen => "HALF",
            _ => "FOLDED",
        };

        /// <summary>Keeps everything in view on any screen shape, and again after every fold.</summary>
        private void FrameCamera()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen == _framedFor || screen.x == 0 || screen.y == 0)
            {
                return;
            }

            _framedFor = screen;
            float halfHeight = Mathf.Tan(stageCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float halfWidth = halfHeight * screen.x / screen.y;
            float distance = Mathf.Max(_view.extents.y / halfHeight, _view.extents.x / halfWidth) + _view.extents.z;
            stageCamera.transform.position = _view.center - (stageCamera.transform.forward * (distance * 1.12f));
        }

        private GameObject Create(string objectName, VoxelVolume volume, float voxelMetres, Vector3 pivot)
        {
            var result = new GameObject(objectName, typeof(MeshFilter), typeof(MeshRenderer));
            result.transform.SetParent(transform, false);
            result.GetComponent<MeshFilter>().sharedMesh = VoxelMeshBuilder.Build(volume, _palette, voxelMetres, pivot);
            result.GetComponent<MeshRenderer>().sharedMaterial = voxelMaterial;
            return result;
        }

        private byte IdOf(string key) => _rules.Materials.ByKey(key).Id;
    }
}
