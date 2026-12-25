#nullable enable
using System;
using Halt.Core.Voxels;
using Unity.Collections;
using UnityEngine;

namespace HaltNine.Voxel.XRay
{
    /// <summary>
    /// The lit glass that shows an X-ray plate. One pixel of the image is one voxel of the bag, and
    /// its value is the density the core worked out. The shader turns that into colour. It never
    /// smooths, sharpens or fills anything in. Every plate is drawn as large as the glass allows. The
    /// glass around it glows like a spot of the plate where nothing is in the way, and it throws the
    /// same light on its cabinet for every bag.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class XRayGlass : MonoBehaviour
    {
        // Looking through more slices adds up more density. Up to this many, the scale grows with them.
        private const int SlicesForFullScale = 7;

        // The mean density of a voxel that counts as dense. Leather has 48, brass 210.
        private const float DensePerSlice = 120f;

        // How much of the glass a plate may fill. The rest shows that the bag ends there.
        private const float Fill = 0.9f;

        // The light hangs this far before the glass, so that the frame and the dials catch it too.
        private const float SpillBefore = 0.2f;
        private const float SpillRange = 0.8f;

        private static readonly Color SpillColour = new Color(0.44f, 0.82f, 0.84f);

        private static readonly int PlaceId = Shader.PropertyToID("_Place");
        private static readonly int ImageId = Shader.PropertyToID("_Image");
        private static readonly int DenseId = Shader.PropertyToID("_Dense");
        private static readonly int PowerId = Shader.PropertyToID("_Power");

        private Texture2D _image = null!;
        private Mesh _mesh = null!;
        private MaterialPropertyBlock _properties = null!;
        private MeshRenderer _renderer = null!;
        private XRayPlate? _plate;
        private Vector2 _size;
        private Light _spill = null!;
        private float _spillStrength = 0.14f;
        private float _power = 1f;

        /// <summary>The first slice shown, counted from the front, and the slice after the last one.</summary>
        public int FromSlice { get; private set; }

        public int ToSlice { get; private set; }

        /// <summary>How brightly the glass is lit, 0 to 1. The image is only visible when it is lit.</summary>
        public float Power
        {
            get => _power;
            set
            {
                _power = Mathf.Clamp01(value);
                ApplyProperties();
            }
        }

        /// <summary>
        /// The light that falls from the lit glass on the cabinet and the desk before it. It follows only
        /// <see cref="Power"/> and never the picture, so it tells nothing about a bag. 0 turns it off.
        /// </summary>
        public float SpillStrength
        {
            get => _spillStrength;
            set
            {
                _spillStrength = Mathf.Max(0f, value);
                ApplyProperties();
            }
        }

        /// <summary>How large one voxel of the bag is on the glass, in metres. 0 without a plate.</summary>
        public float VoxelOnGlass => _plate == null ? 0f : Mathf.Min(_size.x * Fill / _plate.Width, _size.y * Fill / _plate.Height);

        /// <param name="width">The size of the glass, in voxels of the thing that holds it. Every plate is fitted to it.</param>
        public static XRayGlass Create(int width, int height, float voxelMetres, Material material, Transform? parent)
        {
            var holder = new GameObject("X-ray Glass");
            holder.transform.SetParent(parent, false);
            var glass = holder.AddComponent<XRayGlass>();
            glass._image = MakeImage(1, 1);
            var size = new Vector3(width, height) * voxelMetres;
            glass._size = size;
            glass._mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, new Vector3(0f, size.y), size, new Vector3(size.x, 0f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                hideFlags = HideFlags.DontSave,
            };
            glass.GetComponent<MeshFilter>().sharedMesh = glass._mesh;
            glass._renderer = glass.GetComponent<MeshRenderer>();
            glass._renderer.sharedMaterial = material;
            glass._properties = new MaterialPropertyBlock();
            glass._spill = new GameObject("X-ray Spill").AddComponent<Light>();
            glass._spill.transform.SetParent(holder.transform, false);
            glass._spill.transform.localPosition = new Vector3(size.x / 2f, size.y / 2f, -SpillBefore);
            glass._spill.type = LightType.Point;
            glass._spill.color = SpillColour;
            glass._spill.range = SpillRange;
            glass._spill.shadows = LightShadows.None;
            glass.Clear();
            return glass;
        }

        /// <summary>Puts a plate in the middle of the glass, as large as it fits, with all slices shown.</summary>
        public void Show(XRayPlate plate)
        {
            if (_image.width != plate.Width || _image.height != plate.Height)
            {
                Remove(_image);
                _image = MakeImage(plate.Width, plate.Height);
            }

            _plate = plate;
            ShowSlices(0, plate.Slices);
        }

        /// <summary>Takes the plate out.</summary>
        public void Clear()
        {
            _plate = null;
            FromSlice = 0;
            ToSlice = 0;
            Draw();
        }

        /// <summary>Looks through only some of the slices. At least one is always shown.</summary>
        public void ShowSlices(int from, int to)
        {
            if (_plate == null)
            {
                return;
            }

            FromSlice = Mathf.Clamp(from, 0, _plate.Slices - 1);
            ToSlice = Mathf.Clamp(to, FromSlice + 1, _plate.Slices);
            Draw();
        }

        /// <summary>Where a spot of the plate, in voxels of the bag, is on the glass. In the glass's own axes.</summary>
        public Vector3 PlaceOf(float x, float y)
        {
            if (_plate == null)
            {
                throw new InvalidOperationException("There is no plate in the glass.");
            }

            var fromMiddle = new Vector2(x - (_plate.Width / 2f), y - (_plate.Height / 2f));
            return (_size / 2f) + (fromMiddle * VoxelOnGlass);
        }

        /// <summary>The place on the plate, in voxels of the bag, where the ray meets the glass. False outside the plate.</summary>
        public bool TryHit(Ray ray, out int x, out int y)
        {
            x = 0;
            y = 0;
            var glass = new Plane(-transform.forward, transform.position);
            if (_plate == null || !glass.Raycast(ray, out float distance))
            {
                return false;
            }

            Vector3 place = transform.InverseTransformPoint(ray.GetPoint(distance));
            x = Mathf.FloorToInt(((place.x - (_size.x / 2f)) / VoxelOnGlass) + (_plate.Width / 2f));
            y = Mathf.FloorToInt(((place.y - (_size.y / 2f)) / VoxelOnGlass) + (_plate.Height / 2f));
            return x >= 0 && y >= 0 && x < _plate.Width && y < _plate.Height;
        }

        private void Draw()
        {
            if (_plate != null)
            {
                NativeArray<ushort> pixels = _image.GetPixelData<ushort>(0);
                for (int y = 0; y < _plate.Height; y++)
                {
                    for (int x = 0; x < _plate.Width; x++)
                    {
                        pixels[(y * _plate.Width) + x] = (ushort)_plate.Density(x, y, FromSlice, ToSlice);
                    }
                }

                _image.Apply(updateMipmaps: false);
            }

            ApplyProperties();
        }

        private void ApplyProperties()
        {
            // From the glass to the voxels of the bag: how many there are across it, and which lies at its low corner.
            // Without a plate every spot is outside of it.
            var place = new Vector4(0f, 0f, -1f, -1f);
            if (_plate != null)
            {
                Vector2 across = _size / VoxelOnGlass;
                place = new Vector4(across.x, across.y, (_plate.Width - across.x) / 2f, (_plate.Height - across.y) / 2f);
            }

            _properties.SetVector(PlaceId, place);
            _properties.SetTexture(ImageId, _image);
            _properties.SetFloat(DenseId, DensePerSlice * Mathf.Clamp(ToSlice - FromSlice, 1, SlicesForFullScale));
            _properties.SetFloat(PowerId, _power);
            _renderer.SetPropertyBlock(_properties);
            _spill.intensity = _spillStrength * _power;
            _spill.enabled = _spill.intensity > 0f;
        }

        private static Texture2D MakeImage(int width, int height) => new Texture2D(width, height, TextureFormat.R16, mipChain: false, linear: true)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };

        private static void Remove(UnityEngine.Object thing)
        {
            if (Application.isPlaying)
            {
                Destroy(thing);
            }
            else
            {
                DestroyImmediate(thing);
            }
        }

        private void OnDestroy()
        {
            Remove(_image);
            Remove(_mesh);
        }
    }
}
