#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The angle of the front of a bag while it opens. The latches go first. Then the front pops loose,
    /// falls faster and faster like any door on a hinge, slams down and bounces once. With less
    /// motion it eases down.
    /// </summary>
    internal sealed class Lid
    {
        public const float LyingFlat = -90f;

        /// <summary>The latches need this long. The sound of the leather begins at the same moment.</summary>
        public const float LatchSeconds = 0.12f;

        private const float LongestStep = 1f / 120f;
        private const float Pop = -95f;

        // Three times gravity over twice the height of a front of 27 cm, in degrees.
        private const float Fall = 3100f;
        private const float Bounce = 0.42f;
        private const float SlowestBounce = 130f;

        private readonly Spring _ease = new Spring(1.5f, 1f, 0.02f);
        private float _wait;
        private float _speed;

        /// <summary>0 is shut and <see cref="LyingFlat"/> is down on the desk.</summary>
        public float Angle { get; private set; }

        public bool IsOpen { get; private set; }

        public bool IsStill { get; private set; } = true;

        /// <summary>It has touched the desk.</summary>
        public bool HasHit { get; private set; }

        public void Open()
        {
            IsOpen = true;
            IsStill = false;
            HasHit = false;
            _wait = Options.ReducedMotion ? 0f : LatchSeconds;
            _speed = Pop;
            _ease.JumpTo(0f);
            _ease.Target = LyingFlat;
        }

        public void Shut()
        {
            IsOpen = false;
            IsStill = true;
            HasHit = false;
            Angle = 0f;
        }

        public void Finish()
        {
            IsStill = true;
            HasHit = IsOpen;
            Angle = IsOpen ? LyingFlat : 0f;
        }

        /// <returns>True in the one moment in which it comes down.</returns>
        public bool Tick(float seconds)
        {
            if (IsStill)
            {
                return false;
            }

            bool hadHit = HasHit;
            if (Options.ReducedMotion)
            {
                _ease.Tick(seconds);
                Angle = _ease.Value;
                if (_ease.IsStill)
                {
                    Finish();
                }

                return HasHit && !hadHit;
            }

            seconds = Mathf.Min(seconds, 0.05f);
            while (seconds > 0f && !IsStill)
            {
                float step = Mathf.Min(seconds, LongestStep);
                seconds -= step;
                if (_wait > 0f)
                {
                    _wait -= step;
                    continue;
                }

                _speed -= Fall * Mathf.Sin(-Angle * Mathf.Deg2Rad) * step;
                Angle += _speed * step;
                if (Angle > LyingFlat)
                {
                    continue;
                }

                Angle = LyingFlat;
                HasHit = true;
                _speed *= -Bounce;
                if (_speed < SlowestBounce)
                {
                    Finish();
                }
            }

            return HasHit && !hadHit;
        }
    }
}
