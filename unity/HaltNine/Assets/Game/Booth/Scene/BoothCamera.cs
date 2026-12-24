#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>What the camera looks at.</summary>
    internal enum Shot
    {
        /// <summary>The passenger in the window and the bag in front of them.</summary>
        Desk,
        Bag,
        Plate,
        Board,

        /// <summary>The Board with its lever, before a pull.</summary>
        Lever,
    }

    /// <summary>
    /// Moves the one camera between shots. Each shot is a box that has to fit into the part of the
    /// screen that no panel covers, so it works on every screen shape.
    /// </summary>
    internal sealed class BoothCamera
    {
        private const float MoveSeconds = 0.45f;
        private const float FogBehind = 0.7f;
        private const float FogDepth = 6.5f;

        private readonly Camera _camera;
        private Pose _from;
        private Pose _to;
        private float _time = 1f;
        private readonly Spring _shake = new Spring(9f, 0.22f, 0.00005f);
        private readonly Spring _push = new Spring(7f, 0.35f, 0.00005f);
        private float _drift;
        private bool _placed;

        public BoothCamera(Camera camera)
        {
            _camera = camera;
        }

        public Camera Camera => _camera;

        /// <summary>On the way to another shot. What lies under a finger is about to change.</summary>
        public bool IsMoving => _time < 0.9f;

        /// <param name="open">The free part of the screen, from 0 to 1 with the origin at the lower left.</param>
        public void Aim(Bounds box, float pitch, Rect open, float aspect, bool atOnce)
        {
            Pose next = Fit(box, Quaternion.Euler(pitch, 0f, 0f), open, _camera.fieldOfView, aspect);
            if (_placed && !atOnce && next == _to)
            {
                return;
            }

            _from = _placed && !atOnce ? new Pose(_camera.transform.position, _camera.transform.rotation) : next;
            _to = next;
            _time = _placed && !atOnce ? 0f : 1f;
            _placed = true;

            // A small opening puts the camera far back. The fog moves with it, so the booth stays as clear as it is.
            float distance = Vector3.Dot(box.center - next.position, next.rotation * Vector3.forward);
            RenderSettings.fogStartDistance = distance + FogBehind;
            RenderSettings.fogEndDistance = distance + FogBehind + FogDepth;
            Apply();
        }

        /// <summary>A knock against the booth. The picture gives way downwards and to the side the blow went.</summary>
        /// <param name="strength">From 0 to 1.</param>
        /// <param name="sideways">From -1 for left to 1 for right.</param>
        public void Shake(float strength, float sideways)
        {
            _shake.Kick(0.35f * strength);
            _push.Kick(-0.22f * strength * sideways);
        }

        public void Tick(float seconds)
        {
            if (!Options.ReducedMotion)
            {
                _drift += seconds;
                Apply();
            }

            if (!_shake.IsStill || !_push.IsStill)
            {
                _shake.Tick(seconds);
                _push.Tick(seconds);
                Apply();
            }

            if (_time < 1f)
            {
                _time = Mathf.Min(1f, _time + (seconds / MoveSeconds));
                Apply();
            }
        }

        /// <summary>How far ahead of the camera a place lies once it has arrived at its shot.</summary>
        public float DistanceTo(Vector3 place) => Vector3.Dot(place - _to.position, _to.rotation * Vector3.forward);

        public void Finish()
        {
            _time = 1f;
            _shake.Finish();
            _push.Finish();
            Apply();
        }

        /// <summary>
        /// The nearest place from which the whole box is inside the open part. Every side of the open
        /// part is a plane through the camera, so this is exact and needs no search.
        /// </summary>
        internal static Pose Fit(Bounds box, Quaternion rotation, Rect open, float fieldOfView, float aspect)
        {
            float tan = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            float left = ((open.xMin * 2f) - 1f) * tan * aspect;
            float right = ((open.xMax * 2f) - 1f) * tan * aspect;
            float bottom = ((open.yMin * 2f) - 1f) * tan;
            float top = ((open.yMax * 2f) - 1f) * tan;
            Quaternion back = Quaternion.Inverse(rotation);
            float lowX = float.MaxValue, highX = float.MinValue, lowY = float.MaxValue, highY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = back * (box.center + Vector3.Scale(
                    box.extents, new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1)));
                lowX = Mathf.Min(lowX, corner.x - (left * corner.z));
                highX = Mathf.Max(highX, corner.x - (right * corner.z));
                lowY = Mathf.Min(lowY, corner.y - (bottom * corner.z));
                highY = Mathf.Max(highY, corner.y - (top * corner.z));
            }

            float z = Mathf.Min((lowX - highX) / (right - left), (lowY - highY) / (top - bottom));
            var place = new Vector3(
                (lowX + (left * z) + highX + (right * z)) / 2f,
                (lowY + (bottom * z) + highY + (top * z)) / 2f,
                z);
            return new Pose(rotation * place, rotation);
        }

        /// <summary>A millimetre or two, slow enough that nobody sees it move. It keeps the picture alive.</summary>
        private Vector3 Drifting() => Options.ReducedMotion
            ? Vector3.zero
            : new Vector3(Mathf.Sin(_drift * 0.31f) * 0.0022f, Mathf.Sin(_drift * 0.23f) * 0.0014f, 0f);

        private void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, _time);
            _camera.transform.SetPositionAndRotation(
                Vector3.Lerp(_from.position, _to.position, t) + new Vector3(_push.Value, _shake.Value, 0f) + Drifting(), Quaternion.Slerp(_from.rotation, _to.rotation, t));
        }
    }
}
