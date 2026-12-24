#if HALT_PLAY_LOG
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using HaltNine.Voxel.Look;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HaltNine.Booth
{
    /// <summary>
    /// Measures how smoothly the game runs while somebody really plays it, and writes it to play.txt in
    /// the app's own folder. It holds only times and never leaves the device. It exists only in builds
    /// with HALT_PLAY_LOG. It is off unless somebody runs tools/mac/build_android.sh with HALT_PLAY_LOG=1.
    /// </summary>
    internal sealed class PlayLog
    {
        private const float WriteEvery = 10f;
        private const float StepsPerMillisecond = 4f;
        private const float SlowFrame = 20f;

        private readonly string _file;
        private readonly string _earlier;
        private readonly Dictionary<string, Frames> _screens = new Dictionary<string, Frames>();
        private readonly Dictionary<string, List<double>> _works = new Dictionary<string, List<double>>();
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private float _sinceWrite;

        public PlayLog(string folder)
        {
            _file = Path.Combine(folder, "play.txt");
            _earlier = ReadEarlier(_file);
        }

        public void Tick(ScreenShape shape)
        {
            // The first frames after a start load things, which says nothing about playing.
            float seconds = Time.unscaledDeltaTime;
            if (Time.realtimeSinceStartup < 4f)
            {
                return;
            }

            string screen = shape.Layout + " " + shape.Width + "x" + shape.Height;
            if (!_screens.TryGetValue(screen, out Frames? frames))
            {
                frames = new Frames();
                _screens.Add(screen, frames);
            }

            FrameTimingManager.CaptureFrameTimings();
            bool hasTiming = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
            frames.Add(seconds * 1000f, hasTiming ? _timing[0].cpuMainThreadFrameTime : 0d, hasTiming ? _timing[0].gpuFrameTime : 0d);
            _sinceWrite += seconds;
            if (_sinceWrite > WriteEvery)
            {
                Write();
            }
        }

        /// <summary>Notes how long one piece of work took, for example a cut from the tap to the new picture.</summary>
        public void Note(string work, Stopwatch watch)
        {
            if (!_works.TryGetValue(work, out List<double>? times))
            {
                times = new List<double>();
                _works.Add(work, times);
            }

            times.Add(watch.Elapsed.TotalMilliseconds);
        }

        public void Write()
        {
            _sinceWrite = 0f;
            var text = new StringBuilder(_earlier);
            text.Append("== ").Append(Application.version).Append(", ").Append(QualityPresets.Names[(int)QualityPresets.Current]).Append(" ==\n");
            foreach (KeyValuePair<string, Frames> screen in _screens)
            {
                text.Append(screen.Key).Append(": ").Append(screen.Value).Append('\n');
            }

            foreach (KeyValuePair<string, List<double>> work in _works)
            {
                var sorted = new List<double>(work.Value);
                sorted.Sort();
                text.AppendFormat(
                    CultureInfo.InvariantCulture, "{0}: {1} times, middle {2:0.0} ms, slowest {3:0.0} ms\n",
                    work.Key, sorted.Count, sorted[sorted.Count / 2], sorted[sorted.Count - 1]);
            }

            try
            {
                File.WriteAllText(_file, text.ToString());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("The times could not be written: " + e.Message);
            }
        }

        private static string ReadEarlier(string file)
        {
            const int Most = 20000;
            try
            {
                string text = File.Exists(file) ? File.ReadAllText(file) : "";
                return text.Length > Most ? text.Substring(text.Length - Most) : text;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return "";
            }
        }

        /// <summary>Counts frames by their length, so that hours of play need no more room than a minute.</summary>
        private sealed class Frames
        {
            private readonly int[] _byLength = new int[400];
            private int _count;
            private int _slow;
            private double _seconds;
            private double _mainThread;
            private double _graphics;
            private int _timed;
            private float _slowest;

            public void Add(float milliseconds, double mainThread, double graphics)
            {
                _byLength[Mathf.Clamp((int)(milliseconds * StepsPerMillisecond), 0, _byLength.Length - 1)]++;
                _count++;
                _seconds += milliseconds / 1000d;
                _slowest = Mathf.Max(_slowest, milliseconds);
                if (milliseconds > SlowFrame)
                {
                    _slow++;
                }

                if (mainThread > 0d)
                {
                    _mainThread += mainThread;
                    _graphics += graphics;
                    _timed++;
                }
            }

            public override string ToString() => string.Format(
                CultureInfo.InvariantCulture,
                "{0:0} s, {1:0.0} fps on average, frame middle {2:0.0} ms, 99 of 100 under {3:0.0} ms, slowest {4:0} ms, {5} of {6} frames slower than 50 fps, main thread {7:0.0} ms, graphics {8:0.0} ms",
                _seconds, _count / Math.Max(0.001d, _seconds), At(0.5f), At(0.99f), _slowest, _slow, _count,
                _timed == 0 ? 0d : _mainThread / _timed, _timed == 0 ? 0d : _graphics / _timed);

            private float At(float part)
            {
                int left = Mathf.CeilToInt(_count * part);
                for (int i = 0; i < _byLength.Length; i++)
                {
                    left -= _byLength[i];
                    if (left <= 0)
                    {
                        return (i + 1) / StepsPerMillisecond;
                    }
                }

                return _byLength.Length / StepsPerMillisecond;
            }
        }
    }

    public sealed partial class DayScene
    {
        private PlayLog? _log;

        partial void StartLog() => _log = new PlayLog(Application.persistentDataPath);

        partial void LogFrame() => _log?.Tick(_shape);

        partial void LogWork(string work, Stopwatch watch) => _log?.Note(work, watch);

        partial void WriteLog() => _log?.Write();
    }
}
#endif
