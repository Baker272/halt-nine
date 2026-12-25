#nullable enable
using HaltNine.Voxel.Baked;
using HaltNine.Voxel.Look;
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// The light of the desk lamp and the lit air under its shade. A knock shakes dust out of the shade.
    /// When the Board overloads, the lamp flares up, sinks for a moment and throws sparks. The player
    /// can turn flares and sparks off, and with less motion nothing flies.
    /// </summary>
    internal sealed class LampGlow : MonoBehaviour
    {
        private const int Sides = 28;

        // How much brighter it gets, and the darkest it may sink afterwards.
        private const float FlareStrength = 0.85f;
        private const float Darkest = 0.55f;
        private const float DustFrom = 0.45f;

        private static readonly Color Dust = new Color(1f, 0.74f, 0.42f) * 0.5f;
        private static readonly Color Spark = new Color(1f, 0.62f, 0.22f) * 5f;

        // It swings past once: bright, then too dark, then as before. That is far below three flashes a second.
        private readonly Spring _flare = new Spring(1.15f, 0.34f, 0.004f);
        private System.Random _random = new System.Random(17);
        private Material _air = null!;
        private Color _airColour;
        private Light _key = null!;
        private float _keyStrength;
        private Light _bulb = null!;
        private float _bulbStrength;
        private float _dimmed = 1f;
        private float _radius;
        private Flecks _dust = null!;
        private Flecks _sparks = null!;
        private Transform _room = null!;

        /// <param name="shade">What the lamp hangs in. The lit air swings with it.</param>
        /// <param name="place">The middle of the opening of the shade.</param>
        /// <param name="room">What sparks and dust fly through.</param>
        public static LampGlow Create(Transform shade, Vector3 place, float top, float bottom, float height, Color colour, Transform room, Light key, Light bulb)
        {
            GameObject cone = Cone(shade, place, top, bottom, height, colour);
            var glow = cone.AddComponent<LampGlow>();
            glow._air = cone.GetComponent<MeshRenderer>().sharedMaterial;
            glow._airColour = colour;
            glow._key = key;
            glow._keyStrength = key.intensity;
            glow._bulb = bulb;
            glow._bulbStrength = bulb.intensity;
            glow._radius = top;
            glow._room = room;
            bool isSmall = QualityPresets.Current == QualityPreset.PhoneBattery;
            glow._dust = Flecks.Create("Dust", room, isSmall ? 12 : 40, Dust, weight: 0.5f, drag: 2.6f, streak: 0f);
            glow._sparks = Flecks.Create("Sparks", room, isSmall ? 24 : 96, Spark, weight: 7f, drag: 0.7f, streak: 0.014f);
            return glow;
        }

        /// <summary>How bright the lamp burns at this time of day, where 1 is the working day.</summary>
        public float Dimmed
        {
            set
            {
                _dimmed = value;
                Shine();
            }
        }

        /// <summary>The booth was hit. From 0 to 1.</summary>
        public void Stir(float strength)
        {
            if (Options.ReducedMotion || strength < DustFrom)
            {
                return;
            }

            int count = Mathf.RoundToInt(Mathf.Lerp(3f, 16f, strength));
            for (int i = 0; i < count; i++)
            {
                Vector3 way = AnyWay();
                Vector3 from = _room.InverseTransformPoint(transform.TransformPoint(way * _radius * Between(0.4f, 1f)));
                _dust.Throw(from, (way * Between(0.02f, 0.2f)) + (Vector3.down * Between(0f, 0.25f)), Between(0.0016f, 0.0034f), Between(1.1f, 2.4f));
            }
        }

        /// <summary>Far too much current. Sparks also fly from other places where the wires run.</summary>
        /// <param name="wires">Places in the room.</param>
        public void Overload(params Vector3[] wires)
        {
            if (Options.NoFlash)
            {
                return;
            }

            _flare.JumpTo(1f);
            _flare.Target = 0f;
            if (Options.ReducedMotion)
            {
                return;
            }

            Burst(_room.InverseTransformPoint(transform.position), 26, 1.5f);
            foreach (Vector3 wire in wires)
            {
                Burst(wire, 18, 1.1f);
            }
        }

        public void Finish()
        {
            _flare.Finish();
            _dust.Finish();
            _sparks.Finish();
            Shine();
        }

        private static GameObject Cone(Transform parent, Vector3 place, float top, float bottom, float height, Color colour)
        {
            var points = new Vector3[(Sides + 1) * 2];
            var normals = new Vector3[points.Length];
            var fade = new Vector2[points.Length];
            var triangles = new int[Sides * 6];
            for (int i = 0; i <= Sides; i++)
            {
                float angle = i * 2f * Mathf.PI / Sides;
                var way = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                points[i * 2] = way * top;
                points[(i * 2) + 1] = (way * bottom) + (Vector3.down * height);
                normals[i * 2] = normals[(i * 2) + 1] = way;
                fade[(i * 2) + 1] = Vector2.up;
                if (i < Sides)
                {
                    int first = i * 2;
                    new[] { first, first + 2, first + 1, first + 1, first + 2, first + 3 }.CopyTo(triangles, i * 6);
                }
            }

            var glow = new GameObject("Lamp Glow", typeof(MeshFilter), typeof(MeshRenderer));
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = place;
            glow.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "Lamp Glow", vertices = points, normals = normals, uv = fade, triangles = triangles };
            var material = new Material(Resources.Load<Shader>("LampGlow")) { name = "Lamp Glow", color = colour };
            var renderer = glow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return glow;
        }

        private void Update()
        {
            if (!_flare.IsStill)
            {
                _flare.Tick(Time.deltaTime);
                Shine();
            }
        }

        /// <summary>The lamp, the air under it and the light that comes back from the walls all follow one number.</summary>
        private void Shine()
        {
            float strength = _dimmed * Mathf.Max(Darkest, 1f + (_flare.Value * FlareStrength));
            _key.intensity = _keyStrength * strength;
            _bulb.intensity = _bulbStrength * strength;
            _air.color = _airColour * strength;
            if (BoothMood.Now.IsBaked)
            {
                BakedLight.SetStrength(_key, BoothMood.Now.ColdColour, BoothMood.Now.Cold);
            }
        }

        private void Burst(Vector3 from, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 way = (AnyWay() * Between(0.25f, 1f)) + (Vector3.up * Between(-0.2f, 0.9f));

                // Never into the wall behind the Board.
                way.z = -Mathf.Abs(way.z);
                _sparks.Throw(from, way * speed, Between(0.003f, 0.0055f), Between(0.45f, 1.15f));
            }
        }

        private Vector3 AnyWay()
        {
            float angle = Between(0f, 2f * Mathf.PI);
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        private float Between(float low, float high) => low + ((high - low) * (float)_random.NextDouble());
    }
}
