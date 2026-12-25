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
        private static readonly Rect WholeScreen = new Rect(0f, 0f, 1f, 1f);

        private readonly Camera _camera;
        private Pose _from;
        private Pose _to;
        private float _time = 1f;
        private readonly Spring _shake = new Spring(9f, 0.22f, 0.00005f);
        private readonly Spring _push = new Spring(7f, 0.35f, 0.00005f);
        private float _drift;
        private float _fromView;
        private float _toView;
        private float _view;
        private Rect _fromOpen = WholeScreen;
        private Rect _toOpen = WholeScreen;
        private Rect _open = WholeScreen;
        private Rect _drawn = WholeScreen;
        private float _aspect = 1f;
        private bool _placed;

        public BoothCamera(Camera camera)
        {
            _camera = camera;
        }

        public Camera Camera => _camera;

        /// <summary>On the way to another shot. What lies under a finger is about to change.</summary>
        public bool IsMoving => _time < 0.9f;

        /// <param name="open">The hole between the panels, from 0 to 1 with the origin at the lower left.</param>
        /// <param name="aspect">The width of the whole screen divided by its height.</param>
        /// <param name="drawsAll">Whether the room also shows around the hole. If not, nothing is drawn there.</param>
        public void Aim(Framing shot, Rect open, float aspect, bool drawsAll, bool atOnce)
        {
            Pose next = Fit(shot.Box, Quaternion.Euler(shot.Pitch, 0f, 0f), WholeScreen, shot.View, open.width / open.height * aspect);
            if (_placed && !atOnce && next == _to && open == _toOpen)
            {
                return;
            }

            bool moves = _placed && !atOnce;
            _from = moves ? new Pose(_camera.transform.position, _camera.transform.rotation) : next;
            _fromView = moves ? _view : shot.View;
            _to = next;
            _toView = shot.View;
            _time = moves ? 0f : 1f;
            _placed = true;
            _fromOpen = moves ? _open : open;
            _toOpen = open;
            _aspect = aspect;
            _drawn = drawsAll ? WholeScreen : open;
            _camera.rect = _drawn;

            // A small opening puts the camera far back. The fog moves with it, so the booth stays as clear as it is.
            float distance = DistanceTo(Places.Bag);
            RenderSettings.fogStartDistance = distance + FogBehind;
            RenderSettings.fogEndDistance = distance + FogBehind + FogDepth;
            Apply();
        }

        /// <param name="screen">A place on the whole screen, from 0 to 1 with the origin at the lower left.</param>
        public Ray RayThrough(Vector2 screen) => _camera.ViewportPointToRay(new Vector3(
            (screen.x - _drawn.xMin) / _drawn.width, (screen.y - _drawn.yMin) / _drawn.height, 0f));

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

        /// <summary>
        /// The middle of the hole is the middle of the lens, wherever the hole is on the screen. What is
        /// drawn around it only goes on from there.
        /// </summary>
        private Matrix4x4 Lens()
        {
            float up = Mathf.Tan(_view * 0.5f * Mathf.Deg2Rad) * _camera.nearClipPlane;
            float side = up * _open.width / _open.height * _aspect;
            Vector2 middle = _open.center;
            return Matrix4x4.Frustum(
                (_drawn.xMin - middle.x) / (_open.width / 2f) * side,
                (_drawn.xMax - middle.x) / (_open.width / 2f) * side,
                (_drawn.yMin - middle.y) / (_open.height / 2f) * up,
                (_drawn.yMax - middle.y) / (_open.height / 2f) * up,
                _camera.nearClipPlane,
                _camera.farClipPlane);
        }

        /// <summary>A millimetre or two, slow enough that nobody sees it move. It keeps the picture alive.</summary>
        private Vector3 Drifting() => Options.ReducedMotion
            ? Vector3.zero
            : new Vector3(Mathf.Sin(_drift * 0.31f) * 0.0022f, Mathf.Sin(_drift * 0.23f) * 0.0014f, 0f);

        private void Apply()
        {
            float t = Mathf.SmoothStep(0f, 1f, _time);
            _view = Mathf.Lerp(_fromView, _toView, t);

            // The hole changes at once, and the lens follows. So at first the new hole shows the old picture.
            _open = Rect.MinMaxRect(
                Mathf.Lerp(_fromOpen.xMin, _toOpen.xMin, t),
                Mathf.Lerp(_fromOpen.yMin, _toOpen.yMin, t),
                Mathf.Lerp(_fromOpen.xMax, _toOpen.xMax, t),
                Mathf.Lerp(_fromOpen.yMax, _toOpen.yMax, t));
            _camera.projectionMatrix = Lens();
            _camera.transform.SetPositionAndRotation(
                Vector3.Lerp(_from.position, _to.position, t) + new Vector3(_push.Value, _shake.Value, 0f) + Drifting(), Quaternion.Slerp(_from.rotation, _to.rotation, t));
        }
    }
}
