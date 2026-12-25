#nullable enable
using System.Globalization;
using UnityEngine;

namespace HaltNine.Debugging
{
    /// <summary>The frame rate of the last second and the longest frame in it.</summary>
    internal sealed class FrameRate
    {
        private float _seconds;
        private float _slowest;
        private int _frames;

        public string Text { get; private set; } = "";

        /// <summary>True when the text is new.</summary>
        public bool Tick(float seconds)
        {
            _seconds += seconds;
            _slowest = Mathf.Max(_slowest, seconds);
            _frames++;
            if (_seconds < 1f)
            {
                return false;
            }

            Text = string.Format(CultureInfo.InvariantCulture, "{0:0} fps, slowest {1:0} ms", _frames / _seconds, _slowest * 1000f);
            _seconds = 0f;
            _slowest = 0f;
            _frames = 0;
            return true;
        }
    }
}
