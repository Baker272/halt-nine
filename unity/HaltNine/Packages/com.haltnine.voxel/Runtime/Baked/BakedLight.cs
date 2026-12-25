#nullable enable
using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace HaltNine.Voxel.Baked
{
    /// <summary>
    /// The light that Blender worked out for the booth, read from the files that
    /// com.haltnine.film/README.md describes. While it is shown, every voxel thing in the booth takes
    /// its bounced and cold light from here instead of the flat room light. Without it nothing changes.
    /// </summary>
    public sealed class BakedLight : IDisposable
    {
        private const int Version = 1;
        private const int Sides = 6;

        private static readonly int OnId = Shader.PropertyToID("_HaltLightOn");
        private static readonly int LampId = Shader.PropertyToID("_HaltLightLamp");
        private static readonly int StillId = Shader.PropertyToID("_HaltLightStill");
        private static readonly int NextStillId = Shader.PropertyToID("_HaltLightNextStill");
        private static readonly int NextPartId = Shader.PropertyToID("_HaltLightNextPart");
        private static readonly int ToBoothId = Shader.PropertyToID("_HaltLightToBooth");
        private static readonly int LowId = Shader.PropertyToID("_HaltLightLow");
        private static readonly int HighId = Shader.PropertyToID("_HaltLightHigh");
        private static readonly int CountsId = Shader.PropertyToID("_HaltLightCounts");
        private static readonly int LampColourId = Shader.PropertyToID("_HaltLightLampColour");
        private static readonly int StillColourId = Shader.PropertyToID("_HaltLightStillColour");

        private static readonly int LampBounceId = Shader.PropertyToID("_LampBounce");

        private static BakedLight? _shown;

        private readonly uint[][] _numbers;

        // Made when they are first shown. Three times of day share one lamp layer, so two of those are never needed.
        private readonly Texture3D?[] _textures;

        private BakedLight(Header header, uint[][] numbers)
        {
            Low = ToVector(header.low);
            High = ToVector(header.high);
            Counts = new Vector3Int(header.counts[0], header.counts[1], header.counts[2]);
            Lift = header.lift;
            _numbers = numbers;
            _textures = new Texture3D?[numbers.Length];
        }

        public enum Layer
        {
            /// <summary>What bounces when the lamp is lit. Its direct light stays a real light.</summary>
            Lamp,

            /// <summary>All cold light, direct and bounced. It replaces the window light and the flat room light.</summary>
            Still,
        }

        /// <summary>The first and the last point in metres, counted from the middle of the desk top.</summary>
        public Vector3 Low { get; }

        public Vector3 High { get; }

        public Vector3Int Counts { get; }

        /// <summary>The light is looked up this many metres in front of a surface.</summary>
        public float Lift { get; }

        /// <exception cref="FormatException">The files do not fit together, or belong to another version.</exception>
        public static BakedLight Read(string header, byte[] data)
        {
            Header read = JsonUtility.FromJson<Header>(header);
            if (read == null || read.version != Version)
            {
                throw new FormatException("This baked light has version " + read?.version + ". This build reads version " + Version + ".");
            }

            bool isWhole = read.low?.Length == 3 && read.high?.Length == 3 && read.counts?.Length == 3 && read.layers != null
                && read.counts[0] >= 2 && read.counts[1] >= 2 && read.counts[2] >= 2
                && read.low[0] < read.high[0] && read.low[1] < read.high[1] && read.low[2] < read.high[2];
            if (!isWhole)
            {
                throw new FormatException("The header of the baked light is damaged.");
            }

            int inLayer = read.counts![0] * read.counts[1] * read.counts[2] * Sides;
            if (data.Length != inLayer * read.layers!.Length * sizeof(uint))
            {
                throw new FormatException("The baked light has another size than its header says.");
            }

            return new BakedLight(read, new[] { LayerOf("lamp"), LayerOf("still") });

            uint[] LayerOf(string name)
            {
                int layer = Array.IndexOf(read.layers, name);
                if (layer < 0)
                {
                    throw new FormatException("The baked light has no layer called " + name + ".");
                }

                var numbers = new uint[inLayer];
                for (int i = 0; i < inLayer; i++)
                {
                    int at = ((layer * inLayer) + i) * sizeof(uint);
                    numbers[i] = data[at] | ((uint)data[at + 1] << 8) | ((uint)data[at + 2] << 16) | ((uint)data[at + 3] << 24);
                }

                return numbers;
            }
        }

        /// <summary>Reads both files from a Resources folder, where they share one name. Null when they are not there.</summary>
        /// <param name="path">Such as HaltLight/booth.</param>
        public static BakedLight? Load(string path)
        {
            TextAsset? header = null;
            TextAsset? data = null;
            foreach (TextAsset asset in Resources.LoadAll<TextAsset>(path))
            {
                // Resources knows no file endings. Only the header is a text that names its version.
                byte[] bytes = asset.bytes;
                if (System.Text.Encoding.ASCII.GetString(bytes, 0, Math.Min(64, bytes.Length)).Contains("\"version\""))
                {
                    header = asset;
                }
                else
                {
                    data = asset;
                }
            }

            return header != null && data != null ? Read(header.text, data.bytes) : null;
        }

        /// <summary>
        /// Lights every voxel thing with this from now on. Turn the window light and nothing else off
        /// while it is shown, because the cold light is already in here.
        /// </summary>
        /// <param name="booth">The object whose origin is the middle of the desk top. Call this again when it moves.</param>
        public void Show(Transform booth)
        {
            _shown = this;
            Shader.SetGlobalTexture(LampId, TextureOf(Layer.Lamp));
            ShowStill(this, this, 0f);
            Shader.SetGlobalMatrix(ToBoothId, booth.worldToLocalMatrix);
            Shader.SetGlobalVector(LowId, new Vector4(Low.x, Low.y, Low.z, Lift));
            Shader.SetGlobalVector(HighId, High);
            Shader.SetGlobalVector(CountsId, (Vector3)Counts);
            Shader.SetGlobalFloat(OnId, 1f);
        }

        /// <summary>
        /// Takes the cold light from other bakes of the same booth, such as another time of day, or from a
        /// mix of two. The lamp's layer stays the one of this bake, which has to be the light that is shown.
        /// </summary>
        /// <param name="part">0 is only the first, 1 only the second. A mix costs the shader one more look.</param>
        public void ShowStill(BakedLight first, BakedLight second, float part)
        {
            if (_shown != this)
            {
                throw new InvalidOperationException("Show this light before it takes the cold light of others.");
            }

            if (!FitsWith(first) || !FitsWith(second))
            {
                throw new ArgumentException("These lights were baked for another box, so their points do not lie in the same places.");
            }

            bool isMix = part > 0f && part < 1f;
            Shader.SetGlobalTexture(StillId, (part >= 1f ? second : first).TextureOf(Layer.Still));
            Shader.SetGlobalTexture(NextStillId, (isMix ? second : first).TextureOf(Layer.Still));
            Shader.SetGlobalFloat(NextPartId, isMix ? part : 0f);
        }

        /// <summary>Back to the flat room light. Every start of the game begins with it.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Hide()
        {
            _shown = null;
            Shader.SetGlobalFloat(OnId, 0f);
            Shader.SetGlobalFloat(NextPartId, 0f);
        }

        /// <summary>
        /// Sets how bright both layers are. Call it whenever the lamp changes, so that the bounced light
        /// swells and dims with it.
        /// </summary>
        /// <param name="lamp">The real lamp.</param>
        /// <param name="cold">The colour of the dusk, as a picker shows it.</param>
        public static void SetStrength(Light lamp, Color cold, float coldStrength)
        {
            bool isLit = lamp.isActiveAndEnabled;
            Shader.SetGlobalVector(LampColourId, isLit ? lamp.color.linear * lamp.intensity : Color.clear);
            Shader.SetGlobalVector(StillColourId, cold.linear * coldStrength);
        }

        /// <summary>
        /// Draws one thing without the bounced light of the lamp. The points of the baked light stand
        /// 8 cm apart, so light from under a thin lamp shade leaks through to its outside. The cold
        /// light and the real lamp still reach it, and nothing else in the scene changes.
        /// </summary>
        /// <param name="thing">One made of voxels. Other properties set on its renderer stay.</param>
        public static void SkipLamp(Renderer thing, bool skip = true)
        {
            var properties = new MaterialPropertyBlock();
            thing.GetPropertyBlock(properties);
            properties.SetFloat(LampBounceId, skip ? 0f : 1f);
            thing.SetPropertyBlock(properties);
        }

        /// <summary>
        /// The light on a white surface, worked out without the graphics card and before any colour or
        /// strength. The shader has to find the same.
        /// </summary>
        /// <param name="spot">On the surface, counted from the middle of the desk top.</param>
        public Vector3 Sample(Layer layer, Vector3 spot, Vector3 normal)
        {
            Vector3 lifted = spot + (normal * Lift);
            var cell = new int[3];
            var part = new float[3];
            for (int axis = 0; axis < 3; axis++)
            {
                float at = Mathf.Clamp01((lifted[axis] - Low[axis]) / (High[axis] - Low[axis])) * (Counts[axis] - 1);
                cell[axis] = Mathf.Min((int)at, Counts[axis] - 2);
                part[axis] = at - cell[axis];
            }

            Vector3 light = Vector3.zero;
            for (int axis = 0; axis < 3; axis++)
            {
                int side = (axis * 2) + (normal[axis] < 0f ? 1 : 0);
                for (int corner = 0; corner < 8; corner++)
                {
                    int x = corner & 1, y = (corner >> 1) & 1, z = corner >> 2;
                    float share = (x == 1 ? part[0] : 1f - part[0]) * (y == 1 ? part[1] : 1f - part[1]) * (z == 1 ? part[2] : 1f - part[2]);
                    int number = cell[0] + x + (Counts.x * (cell[1] + y + (Counts.y * (cell[2] + z + (Counts.z * side)))));
                    light += normal[axis] * normal[axis] * share * Unpack(_numbers[(int)layer][number]);
                }
            }

            return light;
        }

        public void Dispose()
        {
            if (_shown == this)
            {
                Hide();
            }

            foreach (Texture3D? texture in _textures)
            {
                if (texture == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                else
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }
            }
        }

        private bool FitsWith(BakedLight other) =>
            other.Low == Low && other.High == High && other.Counts == Counts && Mathf.Approximately(other.Lift, Lift);

        private Texture3D TextureOf(Layer layer)
        {
            Texture3D? made = _textures[(int)layer];
            if (made == null)
            {
                made = MakeTexture(_numbers[(int)layer]);
                _textures[(int)layer] = made;
            }

            return made;
        }

        private Texture3D MakeTexture(uint[] numbers)
        {
            const GraphicsFormat Packed = GraphicsFormat.E5B9G9R9_UFloatPack32;
            bool canPack = SystemInfo.IsFormatSupported(Packed, GraphicsFormatUsage.Linear);
            var texture = new Texture3D(
                Counts.x,
                Counts.y,
                Counts.z * Sides,
                canPack ? Packed : GraphicsFormat.R16G16B16A16_SFloat,
                TextureCreationFlags.None)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            if (canPack)
            {
                texture.SetPixelData(numbers, 0);
            }
            else
            {
                texture.SetPixels(Array.ConvertAll(numbers, number =>
                {
                    Vector3 light = Unpack(number);
                    return new Color(light.x, light.y, light.z, 1f);
                }));
            }

            texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
            return texture;
        }

        /// <summary>Three numbers of 9 bits that share an exponent of 5 bits.</summary>
        private static Vector3 Unpack(uint number)
        {
            float scale = Mathf.Pow(2f, (int)(number >> 27) - 24);
            return new Vector3(number & 511, (number >> 9) & 511, (number >> 18) & 511) * scale;
        }

        private static Vector3 ToVector(float[] numbers) => new Vector3(numbers[0], numbers[1], numbers[2]);

        /// <summary>The names are those of the file.</summary>
        [Serializable]
        private sealed class Header
        {
#pragma warning disable CS0649, CS8618
            public int version;
            public float[] low;
            public float[] high;
            public int[] counts;
            public float lift;
            public string[] layers;
#pragma warning restore CS0649, CS8618
        }
    }
}
