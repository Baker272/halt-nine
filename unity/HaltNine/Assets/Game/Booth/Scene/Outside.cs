#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core;
using Halt.Core.Flow;
using Halt.Core.Voxels;
using HaltNine.Voxel;
using HaltNine.Voxel.Rigs;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The platform behind the window: snow, a lamp, the train, and as many people as are still on it.
    /// Who they are is not known yet, so the figures are always the same few and say nothing about
    /// the passengers to come.
    /// </summary>
    internal sealed class Outside : MonoBehaviour
    {
        // The train in the sound comes to rest after this, and its couplings go tight after that.
        private const float ArriveSeconds = 6.4f;
        private const float CouplingSeconds = 0.9f;
        private const float LeaveSpeedUp = 1.1f;
        private const float FarAway = 21f;

        // Two wheels follow each other over every joint of the rails, and the joints come faster with the train.
        private const float SecondWheel = 0.13f;
        private const float JointEvery = 1.7f;
        private const float ShortestPause = 0.24f;
        private const float LongestPause = 0.7f;
        private const float CouplingJerk = 0.28f;
        private const float BrakesHiss = 1.4f;
        private const float SteamSeconds = 6.5f;
        private const float Ground = -2.05f;

        // People stand on a step nobody sees, or only their hats would show over the sill.
        private const float FigureGround = -1.6f;
        private const float CoachLength = 9.1f;
        private const float CoachGlow = 1.8f;
        private static readonly int GlowStrength = Shader.PropertyToID("_GlowStrength");

        private static readonly (string Rig, Vector3 Place, float Turn)[] Figures =
        {
            ("rig.bundler", new Vector3(-0.72f, FigureGround, 2.3f), -10f),
            ("rig.stilts", new Vector3(0.2f, FigureGround, 2.9f), 14f),
            ("rig.knitter", new Vector3(-1.5f, FigureGround, 2.7f), 8f),
            ("rig.joiner", new Vector3(-0.3f, FigureGround, 3.3f), -18f),
            ("rig.cloaked", new Vector3(-1.15f, FigureGround, 3.4f), 20f),
        };

        private readonly List<GameObject> _figures = new List<GameObject>();
        private Transform _train = null!;
        private Motion _motion;
        private bool _isHere;
        private bool _hasShown;
        private float _seconds;
        private float _nextRumble;
        private bool _isSecondWheel;
        private bool _isCoupled;
        private float _nextSteam;
        private Steam _steam = null!;

        private enum Motion
        {
            None,
            Arriving,
            Leaving,
        }

        /// <summary>The ground shakes a little. From 0 to 1.</summary>
        public event Action<float>? Rumbled;

        public Haze Haze { get; private set; } = null!;

        public static Outside Create(Shelf shelf, Transform parent)
        {
            var holder = new GameObject("Outside");
            holder.transform.SetParent(parent, false);
            var outside = holder.AddComponent<Outside>();
            outside.Build(shelf);
            return outside;
        }

        public void Show(Observation now, bool atOnce)
        {
            bool isHere = now.Phase == Phase.Train;
            int waiting = isHere ? now.Desk.PassengersOnTrain - now.Desk.PassengersCalled : 0;
            for (int i = 0; i < _figures.Count; i++)
            {
                // Which of them stand there follows from the day alone.
                _figures[(i + now.Day) % _figures.Count].SetActive(i < waiting);
            }

            if (isHere != _isHere)
            {
                _isHere = isHere;
                _motion = isHere ? Motion.Arriving : Motion.Leaving;
                _seconds = 0f;
                _nextRumble = 0f;
                _isSecondWheel = false;
                _isCoupled = false;
                _nextSteam = isHere ? ArriveSeconds - BrakesHiss : CouplingSeconds * 0.4f;
            }

            if (atOnce || !_hasShown || Options.ReducedMotion)
            {
                Finish();
            }

            _hasShown = true;
            Place();
        }

        public void Finish()
        {
            _motion = Motion.None;
            _steam.Finish();
            Place();
        }

        private void Update()
        {
            if (_motion == Motion.None)
            {
                return;
            }

            _seconds += Time.deltaTime;
            float left = _motion == Motion.Arriving ? 1f - (_seconds / ArriveSeconds) : Mathf.Max(0f, _seconds - CouplingSeconds) / ArriveSeconds;
            if (_seconds >= _nextRumble && left > 0f)
            {
                float speed = 2f * FarAway / ArriveSeconds * Mathf.Clamp01(left);
                _nextRumble = _seconds + (_isSecondWheel ? Mathf.Clamp(JointEvery / speed, ShortestPause, LongestPause) : SecondWheel);
                Rumbled?.Invoke((0.05f + (0.09f * Mathf.Clamp01(left))) * (_isSecondWheel ? 0.7f : 1f));
                _isSecondWheel = !_isSecondWheel;
            }

            if (_motion == Motion.Leaving && !_isCoupled && _seconds >= CouplingSeconds)
            {
                // The slack goes out of the couplings, and the whole platform feels it.
                _isCoupled = true;
                Rumbled?.Invoke(CouplingJerk);
            }

            if (_seconds >= _nextSteam && _seconds < SteamSeconds)
            {
                // It hangs in the air behind a train that brakes, and goes along with one that leaves.
                bool isLeaving = _motion == Motion.Leaving;
                _nextSteam = _seconds + (isLeaving ? 0.3f : 0.17f);
                _steam.Blow(isLeaving ? -0.5f : -0.12f);
            }

            if (_motion == Motion.Arriving ? _seconds >= ArriveSeconds : TrainAt() < -FarAway)
            {
                _motion = Motion.None;
            }

            Place();
        }

        private void Place()
        {
            _train.gameObject.SetActive(_isHere || _motion == Motion.Leaving);
            _train.localPosition = new Vector3(_motion == Motion.None ? 0f : TrainAt(), 0f, 0f);
        }

        private float TrainAt()
        {
            if (_motion == Motion.Arriving)
            {
                float left = 1f - Mathf.Clamp01(_seconds / ArriveSeconds);
                return FarAway * left * left;
            }

            float moving = Mathf.Max(0f, _seconds - CouplingSeconds);
            return -LeaveSpeedUp / 2f * moving * moving;
        }

        private void Build(Shelf shelf)
        {
            var snow = new VoxelVolume(200, 4, 120);
            snow.Fill(snow.Bounds, shelf.Material("snow"));
            shelf.Put("Snow", snow, 50, new Vector3(100f, 4f, 0f), transform, new Vector3(0f, Ground, 0.9f));

            _train = new GameObject("Train").transform;
            _train.SetParent(transform, false);

            // They light the snow, but nothing outside may outshine the lamp on the desk.
            var dim = new MaterialPropertyBlock();
            dim.SetFloat(GlowStrength, CoachGlow);
            VoxelVolume coach = shelf.Model("booth_coach").Volume;
            for (int i = 0; i < 2; i++)
            {
                VoxelProp side = shelf.Put(
                    "Coach", coach, 50, new Vector3(coach.SizeX / 2f, 0f, 0f), _train, new Vector3(-0.6f + (i * CoachLength), Ground - 0.35f, 4.3f));
                foreach (MeshRenderer part in side.GetComponentsInChildren<MeshRenderer>())
                {
                    part.SetPropertyBlock(dim);
                }
            }

            BuildHouse(shelf);
            Haze = Haze.Create(transform);
            _steam = Steam.Create(transform);
            shelf.Stand("booth_platform_lamp", transform, new Vector3(0.05f, Ground - 0.45f, 3.7f));
            var lamp = new GameObject("Platform Light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3(0.05f, Ground + 2.2f, 3.3f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.78f, 0.47f);
            lamp.intensity = 5f;
            lamp.range = 4.5f;
            lamp.shadows = LightShadows.None;

            foreach ((string rig, Vector3 place, float turn) in Figures)
            {
                RigView figure = shelf.PutRig(rig, transform, place);
                figure.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
                figure.Joint("head").TurnTo(new Vector3(0f, -turn * 1.5f, 0f));
                _figures.Add(figure.gameObject);
            }

            Drift.Create(shelf, transform, new Vector3(-0.5f, 0.6f, 1.05f), 9, 60, "snow", 0.24f, 0.05f, 1);
            Drift.Create(shelf, transform, new Vector3(-0.5f, 0.4f, 1.7f), 13, 90, "snow", 0.33f, 0.07f, 2);
            Drift.Create(shelf, transform, new Vector3(-0.5f, 0.2f, 2.6f), 18, 110, "snow", 0.42f, 0.09f, 3);
        }

        /// <summary>The other side of the tracks, with a few people still awake.</summary>
        private void BuildHouse(Shelf shelf)
        {
            var house = new VoxelVolume(120, 60, 4);
            house.Fill(new VoxelBox(0, 0, 1, 120, 52, 4), shelf.Material("stone_dark"));
            house.Fill(new VoxelBox(0, 50, 0, 120, 53, 4), shelf.Material("snow"));
            byte lit = shelf.Material("lamp_glass");
            for (int x = 6; x < 114; x += 18)
            {
                for (int pane = 0; pane < 4; pane++)
                {
                    int left = x + (pane % 2 * 5);
                    int low = 26 + (pane / 2 * 7);
                    house.Fill(new VoxelBox(left, low, 0, left + 4, low + 6, 1), lit);
                }
            }

            shelf.Put("House", house, 50, new Vector3(60f, 0f, 0f), transform, new Vector3(-0.4f, Ground - 0.4f, 6.8f));
        }
    }
}
