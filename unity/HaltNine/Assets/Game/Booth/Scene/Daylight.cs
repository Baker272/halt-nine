#nullable enable
using System;
using System.Collections.Generic;
using Halt.Core.Flow;
using HaltNine.Voxel.Baked;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Lets the light in the booth pass from dawn to day to evening. It follows the phase of the day and
    /// nothing else, so it says nothing about a passenger, and it stands still while a case is open:
    /// every case is read in the same light.
    /// </summary>
    internal sealed class Daylight : MonoBehaviour
    {
        // The sun is up when the train stands at the platform.
        private const float PassageSeconds = 6f;

        // Somebody steps up or the day goes on before it is over. That is quick, and still no flash.
        private const float HurriedSeconds = 0.6f;

        private readonly Dictionary<TimeOfDay, BakedLight> _bakes = new Dictionary<TimeOfDay, BakedLight>();
        private LampGlow _lamp = null!;
        private Haze _haze = null!;
        private Light? _platform;
        private float _platformStrength;
        private TimeOfDay _from = TimeOfDay.Day;
        private TimeOfDay _to = TimeOfDay.Day;
        private TimeOfDay _wanted = TimeOfDay.Day;
        private float _way = 1f;
        private bool _isHurried;
        private bool _hasShown;

        /// <summary>The light that is there, or that it is passing to.</summary>
        public TimeOfDay Now => _to;

        public bool IsStill => _way >= 1f && _to == _wanted;

        /// <param name="booth">The object whose origin is the middle of the desk top.</param>
        /// <param name="platform">The cold light behind the window, or null when there is none.</param>
        /// <returns>Null when the light of the working day was never baked.</returns>
        public static Daylight? Create(Transform booth, LampGlow lamp, Haze haze, Light? platform)
        {
            if (BakedLight.Load("HaltLight/booth") is not { } day)
            {
                return null;
            }

            var holder = new GameObject("Daylight");
            holder.transform.SetParent(booth, false);
            var made = holder.AddComponent<Daylight>();
            made._bakes.Add(TimeOfDay.Day, day);
            made.Add(TimeOfDay.Dawn, "HaltLight/dawn");
            made.Add(TimeOfDay.Evening, "HaltLight/evening");
            made._lamp = lamp;
            made._haze = haze;
            made._platform = platform;
            made._platformStrength = platform == null ? 0f : platform.intensity;
            day.Show(booth);
            made.Shine();
            return made;
        }

        public static TimeOfDay TimeOf(Phase phase) => phase switch
        {
            Phase.Dawn => TimeOfDay.Dawn,
            Phase.Train => TimeOfDay.Day,
            Phase.Board => TimeOfDay.Day,
            _ => TimeOfDay.Evening,
        };

        /// <param name="isCaseOpen">Somebody stands at the window.</param>
        public void Show(Phase phase, bool isCaseOpen, bool atOnce)
        {
            _wanted = TimeOf(phase);
            _isHurried = isCaseOpen;
            if (atOnce || !_hasShown)
            {
                Finish();
            }

            _hasShown = true;
        }

        public void Finish()
        {
            _from = _wanted;
            _to = _wanted;
            _way = 1f;
            Shine();
        }

        private void Update()
        {
            if (IsStill)
            {
                return;
            }

            if (_way >= 1f)
            {
                _from = _to;
                _to = _wanted;
                _way = 0f;
            }

            // Only two lights can be mixed, so one passage ends before the next begins.
            bool isLate = _isHurried || _to != _wanted;
            _way = Mathf.Min(1f, _way + (Time.deltaTime / (isLate ? HurriedSeconds : PassageSeconds)));
            Shine();
        }

        private void OnDestroy()
        {
            foreach (BakedLight bake in _bakes.Values)
            {
                bake.Dispose();
            }
        }

        private void Add(TimeOfDay time, string path) =>
            _bakes.Add(time, BakedLight.Load(path) ?? throw new InvalidOperationException("There is no baked light at " + path + "."));

        private void Shine()
        {
            float part = Mathf.SmoothStep(0f, 1f, _way);
            _bakes[TimeOfDay.Day].ShowStill(_bakes[_from], _bakes[_to], part);
            Outlook from = Outlook.Of(_from);
            Outlook to = Outlook.Of(_to);
            _lamp.Dimmed = Mathf.Lerp(from.Lamp, to.Lamp, part);
            _haze.SetColours(Vector3.Lerp(from.HazeFoot, to.HazeFoot, part), Vector3.Lerp(from.HazeTop, to.HazeTop, part));
            if (_platform != null)
            {
                _platform.intensity = _platformStrength * Mathf.Lerp(from.Platform, to.Platform, part);
            }
        }

        /// <summary>
        /// What changes along with the baked light. The numbers are those of assets-src/light/times.py, and
        /// the compare pictures of the bake were drawn with them.
        /// </summary>
        private readonly struct Outlook
        {
            private static readonly Outlook Dawn = new Outlook(0.8f, 1.2f, new Vector3(0.230f, 0.170f, 0.160f), new Vector3(0.130f, 0.092f, 0.098f));
            private static readonly Outlook Day = new Outlook(1f, 1f, new Vector3(0.077f, 0.128f, 0.160f), new Vector3(0.018f, 0.037f, 0.058f));
            private static readonly Outlook Evening = new Outlook(1f, 0.45f, new Vector3(0.036f, 0.052f, 0.100f), new Vector3(0.016f, 0.018f, 0.042f));

            private Outlook(float lamp, float platform, Vector3 hazeFoot, Vector3 hazeTop)
            {
                Lamp = lamp;
                Platform = platform;
                HazeFoot = hazeFoot;
                HazeTop = hazeTop;
            }

            /// <summary>The desk lamp and its bulb, compared with the day.</summary>
            public float Lamp { get; }

            /// <summary>The cold light on the platform, compared with the day.</summary>
            public float Platform { get; }

            public Vector3 HazeFoot { get; }

            public Vector3 HazeTop { get; }

            public static Outlook Of(TimeOfDay time) => time switch
            {
                TimeOfDay.Dawn => Dawn,
                TimeOfDay.Evening => Evening,
                _ => Day,
            };
        }
    }

    internal enum TimeOfDay
    {
        Dawn,
        Day,
        Evening,
    }
}
