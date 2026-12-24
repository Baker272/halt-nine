#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace HaltNine.Voxel.Bodies
{
    /// <summary>
    /// The one place that moves physics on. It steps only while something is awake, so a still desk
    /// costs nothing. Everything that moves by physics has to be added here.
    /// </summary>
    public sealed class StepLoop : MonoBehaviour
    {
        public const float Step = 1f / 60f;

        /// <summary>After a slow frame the desk falls behind a little instead of making the next frame slow too.</summary>
        public const int MostStepsInAFrame = 2;

        private readonly List<Rigidbody> _bodies = new List<Rigidbody>();
        private float _waiting;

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
            body.interpolation = RigidbodyInterpolation.Interpolate;
            _bodies.Add(body);
        }

        public void Remove(Rigidbody body) => _bodies.Remove(body);

        /// <summary>
        /// Lets everything fall and settle at once, for skipped animations, reduced motion and
        /// pictures. What has not come to rest after the longest time is stopped where it is.
        /// </summary>
        public void SettleNow(float longestSeconds = 4f)
        {
            for (float time = 0f; time < longestSeconds && IsAnythingAwake; time += Step)
            {
                TakeStep();
            }

            foreach (Rigidbody body in _bodies)
            {
                if (!body.isKinematic)
                {
                    body.Sleep();
                }
            }

            _waiting = 0f;
        }

        private void Awake()
        {
            Physics.simulationMode = SimulationMode.Script;

            // The engine's own values are for people and cars. Ours are for things of a few centimetres.
            Physics.defaultContactOffset = 0.002f;
            Physics.bounceThreshold = 0.35f;
            Physics.sleepThreshold = 0.004f;
        }

        private void Update()
        {
            if (!IsAnythingAwake)
            {
                _waiting = 0f;
                return;
            }

            _waiting += Time.deltaTime;
            for (int i = 0; i < MostStepsInAFrame && _waiting >= Step; i++)
            {
                TakeStep();
                _waiting -= Step;
            }

            _waiting %= Step;
        }

        private void TakeStep()
        {
            Physics.Simulate(Step);
            StepsTaken++;
        }
    }
}
