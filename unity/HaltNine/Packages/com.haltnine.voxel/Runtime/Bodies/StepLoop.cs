#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// The one place that moves physics on. It steps only while something is awake, so a still desk
    /// costs nothing. Everything that moves by physics has to be added here. There is only ever one.
    ///
    /// A step is as long as a frame, down to 1/120 s. Rigidbody.interpolation does not smooth motion
    /// when a script does the stepping: at 120 frames a second every other move came out three times
    /// as long as the one before it.
    /// </summary>
    public sealed class StepLoop : MonoBehaviour
    {
        /// <summary>The longest step, for screens of 60 frames a second and for settling at once.</summary>
        public const float LongestStep = 1f / 60f;

        private const float ShortestStep = 1f / 120f;

        /// <summary>After a slow frame the desk falls behind a little instead of making the next frame slow too.</summary>
        public const int MostStepsInAFrame = 2;

        private static StepLoop? _only;

        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();

        /// <summary>How many steps ran since the start.</summary>
        public int StepsTaken { get; private set; }

        public bool IsAnythingAwake
        {
            get
            {
                foreach (Rigidbody body in _bodies)
                {
                    if (body.gameObject.activeInHierarchy && !body.isKinematic && !body.IsSleeping())
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public void Add(Rigidbody body)
        {
            body.interpolation = RigidbodyInterpolation.None;
            _bodies.Add(body);
        }

        public void Remove(Rigidbody body) => _bodies.Remove(body);

        /// <summary>
        /// Lets everything fall and settle at once, for skipped animations, reduced motion and
        /// pictures. What has not come to rest after the longest time is stopped where it is.
        /// </summary>
        public void SettleNow(float longestSeconds = 4f)
        {
            for (float time = 0f; time < longestSeconds && IsAnythingAwake; time += LongestStep)
            {
                TakeStep(LongestStep);
            }

            foreach (Rigidbody body in _bodies)
            {
                if (!body.isKinematic)
                {
                    body.Sleep();
                }
            }
        }

        private void Awake()
        {
            if (_only != null)
            {
                Debug.LogError("There is already a StepLoop. A second one would move everything twice, so it is switched off.", this);
                enabled = false;
                return;
            }

            _only = this;
            Physics.simulationMode = SimulationMode.Script;

            // The engine's own values are for people and cars. Ours are for things of a few centimetres.
            Physics.defaultContactOffset = 0.002f;
            Physics.bounceThreshold = 0.35f;
            Physics.sleepThreshold = 0.008f;
        }

        private void OnDestroy()
        {
            if (_only == this)
            {
                _only = null;
            }
        }

        private void Update()
        {
            if (!IsAnythingAwake)
            {
                return;
            }

            // Two steps cover a frame that came late. Whatever is missing beyond that is dropped.
            float seconds = Time.deltaTime;
            int steps = seconds > LongestStep * 1.5f ? MostStepsInAFrame : 1;
            for (int i = 0; i < steps; i++)
            {
                TakeStep(Mathf.Clamp(seconds / steps, ShortestStep, LongestStep));
            }
        }

        private void TakeStep(float seconds)
        {
            Physics.Simulate(seconds);
            StepsTaken++;
        }
    }
}
