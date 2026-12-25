#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Plays the sounds of com.haltnine.audio by their id, as sounds.json lists them. Which variant and
    /// which pitch is only feel, so it comes from its own random numbers.
    /// </summary>
    internal sealed class Sounds : MonoBehaviour
    {
        /// <summary>A button of the flat screens.</summary>
        public const string Tap = "ui.tap";

        private const string Folder = "HaltSounds/";
        private const int Voices = 20;
        private const float FadeSeconds = 0.8f;
        private const float MusicFadeSeconds = 3f;

        private static readonly string[] MusicLayers = { "music.strings", "music.harmonium", "music.wood" };

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly Dictionary<string, AudioSource> _loops = new Dictionary<string, AudioSource>();
        private readonly Dictionary<string, float> _wanted = new Dictionary<string, float>();
        private readonly List<Later> _later = new List<Later>();
        private readonly System.Random _random = new System.Random(3);
        private AudioSource[] _voices = null!;
        private int _next;

        public static Sounds Create(Transform parent)
        {
            var holder = new GameObject("Sounds");
            holder.transform.SetParent(parent, false);
            return holder.AddComponent<Sounds>();
        }

        /// <summary>A sound was due, also when the volume is 0. For tests.</summary>
        internal event Action<string>? Due;

        /// <param name="strength">How loud compared with the finished mix, from 0 to 1.</param>
        /// <param name="step">For sounds that rise: which step. Later steps stay on the last one.</param>
        public void Play(string id, float strength = 1f, float after = 0f, int step = 0, float cents = 0f)
        {
            if (after > 0f)
            {
                _later.Add(new Later(id, strength, Time.time + after, step, cents));
                return;
            }

            Due?.Invoke(id);
            float volume = Options.SoundVolume / 100f * strength;
            if (volume <= 0f)
            {
                return;
            }

            Entry entry = _entries[id];
            AudioSource voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.clip = entry.Clip(PickFile(entry, step));
            voice.volume = entry.Volume * volume;
            voice.pitch = PitchOf(cents + (((float)_random.NextDouble() * 2f) - 1f) * entry.VaryCents);
            voice.Play();
        }

        /// <summary>Fades a loop to this strength. 0 lets it fade out.</summary>
        public void Loop(string id, float strength) => _wanted[id] = strength;

        /// <summary>Drops everything that was still to come, as when an animation is skipped.</summary>
        public void ForgetLater() => _later.Clear();

        private void Awake()
        {
            var list = Resources.Load<TextAsset>(Folder + "sounds");
            foreach (Row row in JsonUtility.FromJson<Table>(list.text).sounds)
            {
                _entries.Add(row.id, new Entry(row));
            }

            // The one sound that is not from our own recipes, so it is not in their list.
            _entries.Add(Tap, new Entry(new Row { id = Tap, files = new[] { "ui/tap_01", "ui/tap_02" }, order = "any", volume = 45, vary_cents = 60 }));

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = AddSource();
            }

            // The three layers of the music belong together, so they start at the same moment and only fade.
            double start = AudioSettings.dspTime + 0.3d;
            foreach (string layer in MusicLayers)
            {
                AudioSource source = StartLoop(layer);
                source.PlayScheduled(start);
            }
        }

        private void Update()
        {
            for (int i = _later.Count - 1; i >= 0; i--)
            {
                Later one = _later[i];
                if (Time.time >= one.At)
                {
                    _later.RemoveAt(i);
                    Play(one.Id, one.Strength, 0f, one.Step, one.Cents);
                }
            }

            foreach (KeyValuePair<string, float> wanted in _wanted)
            {
                bool isMusic = Array.IndexOf(MusicLayers, wanted.Key) >= 0;
                float target = _entries[wanted.Key].Volume * wanted.Value * (isMusic ? Options.MusicVolume : Options.SoundVolume) / 100f;
                if (!_loops.TryGetValue(wanted.Key, out AudioSource? loop))
                {
                    if (target <= 0f)
                    {
                        continue;
                    }

                    loop = StartLoop(wanted.Key);
                    loop.Play();
                }

                float speed = _entries[wanted.Key].Volume / (isMusic ? MusicFadeSeconds : FadeSeconds);
                loop.volume = Mathf.MoveTowards(loop.volume, target, speed * Time.unscaledDeltaTime);
                if (!isMusic)
                {
                    // A silent loop costs time on the phone for nothing.
                    if (loop.volume <= 0f && loop.isPlaying)
                    {
                        loop.Pause();
                    }
                    else if (target > 0f && !loop.isPlaying)
                    {
                        loop.UnPause();
                    }
                }
            }
        }

        private int PickFile(Entry entry, int step)
        {
            if (entry.IsRising)
            {
                return Mathf.Clamp(step, 0, entry.Count - 1);
            }

            int file = _random.Next(entry.Count);
            if (file == entry.Last)
            {
                file = (file + 1) % entry.Count;
            }

            entry.Last = file;
            return file;
        }

        private AudioSource StartLoop(string id)
        {
            AudioSource source = AddSource();
            source.clip = _entries[id].Clip(0);
            source.loop = true;
            source.volume = 0f;
            _loops.Add(id, source);
            return source;
        }

        private AudioSource AddSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private static float PitchOf(float cents) => Mathf.Pow(2f, cents / 1200f);

#pragma warning disable CS0649 // Filled by JsonUtility.
        [Serializable]
        private sealed class Table
        {
            public Row[] sounds = null!;
        }

        [Serializable]
        private sealed class Row
        {
            public string id = null!;
            public string[] files = null!;
            public string order = null!;
            public bool loop;
            public int volume;
            public int vary_cents;
        }
#pragma warning restore CS0649

        private sealed class Entry
        {
            private readonly string[] _files;
            private readonly AudioClip?[] _clips;

            public Entry(Row row)
            {
                _files = row.files;
                _clips = new AudioClip?[row.files.Length];
                IsRising = row.order == "rising";
                Volume = row.volume / 100f;
                VaryCents = row.vary_cents;
            }

            public int Count => _files.Length;

            public bool IsRising { get; }

            public float Volume { get; }

            public int VaryCents { get; }

            public int Last { get; set; } = -1;

            public AudioClip Clip(int file)
            {
                AudioClip? clip = _clips[file];
                if (clip == null)
                {
                    clip = Resources.Load<AudioClip>(Folder + _files[file]);
                    _clips[file] = clip;
                }

                return clip;
            }
        }

        private readonly struct Later
        {
            public Later(string id, float strength, float at, int step, float cents)
            {
                Id = id;
                Strength = strength;
                At = at;
                Step = step;
                Cents = cents;
            }

            public string Id { get; }

            public float Strength { get; }

            public float At { get; }

            public int Step { get; }

            public float Cents { get; }
        }
    }
}
