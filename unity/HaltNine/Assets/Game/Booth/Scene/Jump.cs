#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// How high a loose thing is above the place where it lies. A knock throws it up, it falls, bounces
    /// a little and lies still again at exactly 0. With less motion nothing ever leaves the desk.
    /// </summary>
    internal sealed class Jump
    {
        private const float LongestStep = 1f / 120f;

        // Below this a bounce cannot be seen any more, in metres a second.
        private const float Smallest = 0.06f;

        private readonly float _weight;
        private readonly float _fastestFall;
        private readonly float _bounce;

        /// <param name="weight">How hard it is pulled down, in metres a second every second.</param>
        /// <param name="fastestFall">The air holds a sheet of paper back, and a stamp not at all.</param>
        /// <param name="bounce">The part of its speed that it keeps when it lands.</param>
        public Jump(float weight, float fastestFall, float bounce)
        {
            _weight = weight;
            _fastestFall = fastestFall;
            _bounce = bounce;
        }

        /// <summary>In metres.</summary>
        public float Height { get; private set; }

        public float Speed { get; private set; }

        public bool IsStill => Height == 0f && Speed == 0f;

        /// <summary>Throws it up. What is in the air already is not thrown again by a smaller knock.</summary>
        public void Kick(float speed)
        {
            if (!Options.ReducedMotion)
            {
                Speed = Mathf.Max(Speed, speed);
            }
        }

        public void Finish()
        {
            Height = 0f;
            Speed = 0f;
        }

        public void Tick(float seconds)
        {
            seconds = Mathf.Min(seconds, 0.05f);
            while (seconds > 0f && !IsStill)
            {
                float step = Mathf.Min(seconds, LongestStep);
                seconds -= step;
                Speed = Mathf.Max(Speed - (_weight * step), -_fastestFall);
                Height += Speed * step;
                if (Height <= 0f)
                {
                    Height = 0f;
                    Speed = -Speed * _bounce;
                    if (Speed < Smallest)
                    {
                        Finish();
                    }
                }
            }
        }
    }
}
