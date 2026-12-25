#nullable enable
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Booth
{
    /// <summary>
    /// Small glowing cubes in the air: sparks that fall and bounce on the desk, or dust that sinks
    /// through the light of the lamp. All of one kind are one mesh and one draw call, without physics.
    /// </summary>
    internal sealed class Flecks : MonoBehaviour
    {
        private const int Corners = 24;
        private const float Bounce = 0.38f;

        private static readonly Vector3[] Sides = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        private Fleck[] _flecks = null!;
        private Vector3[] _points = null!;
        private Vector3[] _normals = null!;
        private Vector2[] _fade = null!;
        private Mesh _mesh = null!;
        private MeshRenderer _renderer = null!;
        private Material _material = null!;
        private float _weight;
        private float _drag;
        private float _streak;
        private int _next;

        /// <param name="most">How many there can be at once. A new one takes the place of the oldest.</param>
        /// <param name="weight">How hard they are pulled down, in metres a second every second.</param>
        /// <param name="drag">How quickly the air stops them.</param>
        /// <param name="streak">How much longer they get by flying, in seconds of their way.</param>
        public static Flecks Create(string name, Transform parent, int most, Color colour, float weight, float drag, float streak)
        {
            var holder = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(parent, false);
            var made = holder.AddComponent<Flecks>();
            made._flecks = new Fleck[most];
            made._points = new Vector3[most * Corners];
            made._normals = new Vector3[most * Corners];
            made._fade = new Vector2[most * Corners];
            made._weight = weight;
            made._drag = drag;
            made._streak = streak;
            var triangles = new int[most * Corners / 4 * 6];
            for (int i = 0; i < most * Corners / 4; i++)
            {
                int first = i * 4;
                new[] { first, first + 1, first + 2, first, first + 2, first + 3 }.CopyTo(triangles, i * 6);
            }

            made._mesh = new Mesh { name = name };
            made._mesh.MarkDynamic();
            made._mesh.vertices = made._points;
            made._mesh.normals = made._normals;
            made._mesh.uv = made._fade;
            made._mesh.triangles = triangles;
            made._mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8f);
            holder.GetComponent<MeshFilter>().sharedMesh = made._mesh;
            made._material = new Material(Resources.Load<Shader>("LampGlow")) { name = name, color = colour };
            made._renderer = holder.GetComponent<MeshRenderer>();
            made._renderer.sharedMaterial = made._material;
            made._renderer.shadowCastingMode = ShadowCastingMode.Off;
            made._renderer.receiveShadows = false;
            made.Finish();
            return made;
        }

        /// <param name="place">In the space of the parent.</param>
        public void Throw(Vector3 place, Vector3 speed, float size, float life)
        {
            _flecks[_next] = new Fleck { Place = place, Speed = speed, Size = size, Life = life };
            _next = (_next + 1) % _flecks.Length;
            _renderer.enabled = true;
            enabled = true;
        }

        public void Finish()
        {
            System.Array.Clear(_flecks, 0, _flecks.Length);
            _renderer.enabled = false;
            enabled = false;
        }

        private void Update()
        {
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            bool isAnyLeft = false;
            for (int i = 0; i < _flecks.Length; i++)
            {
                ref Fleck fleck = ref _flecks[i];
                if (fleck.Life > 0f)
                {
                    fleck.Age += seconds;
                    if (fleck.Age >= fleck.Life)
                    {
                        fleck = default;
                    }
                    else
                    {
                        Fly(ref fleck, seconds);
                        isAnyLeft = true;
                    }
                }

                Draw(i, fleck);
            }

            if (!isAnyLeft)
            {
                Finish();
                return;
            }

            _mesh.vertices = _points;
            _mesh.normals = _normals;
            _mesh.uv = _fade;
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_material);
        }

        private void Fly(ref Fleck fleck, float seconds)
        {
            fleck.Speed += Vector3.down * (_weight * seconds);
            fleck.Speed *= Mathf.Exp(-_drag * seconds);
            fleck.Place += fleck.Speed * seconds;
            bool isOverDesk = fleck.Place.z > Places.DeskFront && fleck.Place.z < Places.CounterBack;
            if (isOverDesk && fleck.Place.y < fleck.Size && fleck.Place.y > -0.1f)
            {
                fleck.Place.y = fleck.Size;
                fleck.Speed = new Vector3(fleck.Speed.x * 0.6f, Mathf.Abs(fleck.Speed.y) * Bounce, fleck.Speed.z * 0.6f);
            }
        }

        // A cube that is as long as the way it flies in a moment. A gone one is a point, which draws nothing.
        private void Draw(int index, Fleck fleck)
        {
            float speed = fleck.Speed.magnitude;
            Quaternion turn = speed > 0.01f ? Quaternion.LookRotation(fleck.Speed) : Quaternion.identity;
            var half = new Vector3(fleck.Size, fleck.Size, fleck.Size + (speed * _streak)) * 0.5f;
            float gone = fleck.Life > 0f ? fleck.Age / fleck.Life : 1f;
            int at = index * Corners;
            foreach (Vector3 side in Sides)
            {
                Vector3 normal = turn * side;
                var across = new Vector3(side.y, side.z, side.x);
                Vector3 along = Vector3.Cross(side, across);
                for (int corner = 0; corner < 4; corner++)
                {
                    float a = corner == 0 || corner == 3 ? -1f : 1f;
                    float b = corner < 2 ? -1f : 1f;
                    _points[at] = fleck.Place + (turn * Vector3.Scale(side + (across * a) + (along * b), half));
                    _normals[at] = normal;
                    _fade[at] = new Vector2(0f, gone);
                    at++;
                }
            }
        }

        private struct Fleck
        {
            public Vector3 Place;
            public Vector3 Speed;
            public float Size;
            public float Life;
            public float Age;
        }
    }
}
