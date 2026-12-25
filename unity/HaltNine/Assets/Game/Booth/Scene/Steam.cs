#nullable enable
using HaltNine.Voxel.Look;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Booth
{
    /// <summary>
    /// The steam of the train behind the window. Every puff rises, grows and falls apart. All of them
    /// together are one mesh. It is the same for every passenger and only there while the train moves.
    /// </summary>
    internal sealed class Steam : MonoBehaviour
    {
        // Between the glass and the haze over the platform.
        private const float Nearest = 1.1f;
        private const float Farthest = 1.8f;

        private readonly System.Random _random = new System.Random(23);
        private Puff[] _puffs = null!;
        private Vector3[] _points = null!;
        private Vector4[] _corners = null!;
        private Mesh _mesh = null!;
        private Material _material = null!;
        private MeshRenderer _renderer = null!;
        private int _next;

        public static Steam Create(Transform parent)
        {
            // Every puff covers a good part of the window, and that is what a phone pays for.
            int most = QualityPresets.Current == QualityPreset.PhoneBattery ? 6 : QualityPresets.Current == QualityPreset.PhonePretty ? 12 : 22;
            var holder = new GameObject("Steam", typeof(MeshFilter), typeof(MeshRenderer));
            holder.transform.SetParent(parent, false);
            var steam = holder.AddComponent<Steam>();
            steam._puffs = new Puff[most];
            steam._points = new Vector3[most * 4];
            steam._corners = new Vector4[most * 4];
            var triangles = new int[most * 6];
            for (int i = 0; i < most; i++)
            {
                int first = i * 4;
                new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 }.CopyTo(triangles, i * 6);
            }

            steam._mesh = new Mesh { name = "Steam", vertices = steam._points, triangles = triangles };
            steam._mesh.MarkDynamic();
            steam._mesh.SetUVs(0, steam._corners);
            steam._mesh.bounds = new Bounds(new Vector3(0f, 0f, 1.5f), new Vector3(12f, 6f, 2f));
            holder.GetComponent<MeshFilter>().sharedMesh = steam._mesh;
            steam._material = new Material(Resources.Load<Shader>("Steam")) { name = "Steam" };
            steam._renderer = holder.GetComponent<MeshRenderer>();
            steam._renderer.sharedMaterial = steam._material;
            steam._renderer.shadowCastingMode = ShadowCastingMode.Off;
            steam._renderer.receiveShadows = false;
            steam.Finish();
            return steam;
        }

        /// <summary>One breath of the engine.</summary>
        /// <param name="along">How fast it drifts along the platform, in metres a second.</param>
        public void Blow(float along)
        {
            if (Options.ReducedMotion)
            {
                return;
            }

            _puffs[_next] = new Puff
            {
                Place = new Vector3(Between(-1.3f, 0.9f) - (along * 0.6f), Between(-0.75f, -0.45f), Mathf.Lerp(Farthest, Nearest, (float)_next / _puffs.Length)),
                Speed = new Vector3(along * Between(0.7f, 1.2f), Between(0.3f, 0.5f), 0f),
                Life = Between(2.4f, 3.6f),
                Own = Between(0f, 1f),
            };
            _next = (_next + 1) % _puffs.Length;
            _renderer.enabled = true;
            enabled = true;
        }

        public void Finish()
        {
            System.Array.Clear(_puffs, 0, _puffs.Length);
            _renderer.enabled = false;
            enabled = false;
        }

        private void Update()
        {
            float seconds = Mathf.Min(Time.deltaTime, 0.05f);
            bool isAnyLeft = false;
            for (int i = 0; i < _puffs.Length; i++)
            {
                ref Puff puff = ref _puffs[i];
                puff.Age += seconds;
                bool isThere = puff.Age < puff.Life;
                isAnyLeft |= isThere;
                float gone = isThere ? puff.Age / puff.Life : 1f;

                // It shoots up and then hangs in the cold.
                puff.Speed *= Mathf.Exp(-0.35f * seconds);
                puff.Place += puff.Speed * seconds;
                float half = isThere ? Mathf.Lerp(0.3f, 0.85f, Mathf.Sqrt(gone)) : 0f;
                for (int corner = 0; corner < 4; corner++)
                {
                    float x = corner % 2;
                    float y = corner / 2;
                    _points[(i * 4) + corner] = puff.Place + new Vector3(((x * 2f) - 1f) * half, ((y * 2f) - 1f) * half, 0f);
                    _corners[(i * 4) + corner] = new Vector4(x, y, gone, puff.Own);
                }
            }

            if (!isAnyLeft)
            {
                Finish();
                return;
            }

            _mesh.vertices = _points;
            _mesh.SetUVs(0, _corners);
        }

        private void OnDestroy()
        {
            Destroy(_mesh);
            Destroy(_material);
        }

        private float Between(float low, float high) => low + ((high - low) * (float)_random.NextDouble());

        private struct Puff
        {
            public Vector3 Place;
            public Vector3 Speed;
            public float Life;
            public float Age;
            public float Own;
        }
    }
}
