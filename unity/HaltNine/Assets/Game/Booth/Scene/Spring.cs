#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// One number on a spring. Everything that swings, sinks or settles uses these instead of joints,
    /// because they never blow up and always end exactly at their target. With less motion every spring
    /// is a plain ease: it takes no knocks and never swings past.
    /// </summary>
    internal sealed class Spring
    {
        private const float LongestStep = 1f / 120f;

        private readonly float _stiffness;
        private readonly float _damping;
        private readonly float _easeDamping;
        private readonly float _still;

        /// <param name="swingsPerSecond">How fast it swings.</param>
        /// <param name="damping">0 swings forever, 1 never overshoots.</param>
        /// <param name="still">Closer than this to the target, and slow, counts as arrived.</param>
        public Spring(float swingsPerSecond, float damping, float still = 0.0005f)
        {
            float speed = swingsPerSecond * 2f * Mathf.PI;
            _stiffness = speed * speed;
            _damping = 2f * damping * speed;
            _easeDamping = 2f * speed;
            _still = still;
        }

        public float Value { get; private set; }

        public float Speed { get; private set; }

        public float Target { get; set; }

        public bool IsStill => Value == Target && Speed == 0f;

        public void Kick(float speed) => Speed += Options.ReducedMotion ? 0f : speed;

        public void JumpTo(float value)
        {
            Value = value;
            Target = value;
            Speed = 0f;
        }

        /// <summary>Goes straight to the target, as when an animation is skipped.</summary>
        public void Finish() => JumpTo(Target);

        /// <summary>Turns around at a hard stop, keeping part of the speed.</summary>
        public void StopAt(float limit, bool isUpper, float bounce)
        {
            if (isUpper ? Value > limit : Value < limit)
            {
                Value = limit;
                Speed = (isUpper ? Speed > 0f : Speed < 0f) ? -Speed * bounce : Speed;
            }
        }

        public void Tick(float seconds)
        {
            float damping = Options.ReducedMotion ? _easeDamping : _damping;
            seconds = Mathf.Min(seconds, 0.05f);
            while (seconds > 0f && !IsStill)
            {
                float step = Mathf.Min(seconds, LongestStep);
                seconds -= step;
                Speed += ((_stiffness * (Target - Value)) - (damping * Speed)) * step;
                Value += Speed * step;
                if (Mathf.Abs(Target - Value) < _still && Mathf.Abs(Speed) < _still * 10f)
                {
                    Finish();
                }
            }
        }
    }
}
