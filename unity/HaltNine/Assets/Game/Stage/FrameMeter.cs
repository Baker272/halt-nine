#nullable enable
using UnityEngine;

namespace HaltNine.Stage
{
    /// <summary>Counts frames over one second and remembers the slowest second since the last reset.</summary>
    public sealed class FrameMeter
    {
        private int _frames;
        private float _elapsed;

        public int LastSecond { get; private set; }

        public int SlowestSecond { get; private set; } = int.MaxValue;

        /// <summary>Returns true when a new second is complete.</summary>
        public bool Tick(float seconds)
        {
            _frames++;
            _elapsed += seconds;
            if (_elapsed < 1f)
            {
                return false;
            }

            LastSecond = Mathf.RoundToInt(_frames / _elapsed);
            SlowestSecond = Mathf.Min(SlowestSecond, LastSecond);
            _frames = 0;
            _elapsed = 0f;
            return true;
        }

        public void Reset() => SlowestSecond = int.MaxValue;
    }
}
