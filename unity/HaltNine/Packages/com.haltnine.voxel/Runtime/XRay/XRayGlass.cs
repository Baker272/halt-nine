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
    /// smooths, sharpens or fills anything in.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class XRayGlass : MonoBehaviour
    {
        // Looking through more slices adds up more density. Up to this many, the scale grows with them.
        private const int SlicesForFullScale = 7;

        // The mean density of a voxel that counts as dense. Leather has 48, brass 210.
        private const float DensePerSlice = 120f;

        private static readonly int ImageId = Shader.PropertyToID("_Image");
        private static readonly int DenseId = Shader.PropertyToID("_Dense");
        private static readonly int PowerId = Shader.PropertyToID("_Power");

        private Texture2D _image = null!;
        private Mesh _mesh = null!;
        private MaterialPropertyBlock _properties = null!;
        private MeshRenderer _renderer = null!;
        private XRayPlate? _plate;
        private Vector2Int _corner;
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

        /// <param name="width">The size of the glass in voxels. A plate that is larger does not fit.</param>
        public static XRayGlass Create(int width, int height, float voxelMetres, Material material, Transform? parent)
        {
            var holder = new GameObject("X-ray Glass");
            holder.transform.SetParent(parent, false);
            var glass = holder.AddComponent<XRayGlass>();
            glass._image = new Texture2D(width, height, TextureFormat.R16, mipChain: false, linear: true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            var size = new Vector3(width, height) * voxelMetres;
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
            glass.Clear();
            return glass;
        }

        /// <summary>Puts a plate in the glass, standing on its lower edge in the middle, with all slices shown.</summary>
        public void Show(XRayPlate plate)
        {
            if (plate.Width > _image.width || plate.Height > _image.height)
            {
                throw new ArgumentException("The plate is larger than the glass.", nameof(plate));
            }

            _plate = plate;
            _corner = new Vector2Int((_image.width - plate.Width) / 2, 0);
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
            x = Mathf.FloorToInt(place.x / _mesh.bounds.size.x * _image.width) - _corner.x;
            y = Mathf.FloorToInt(place.y / _mesh.bounds.size.y * _image.height) - _corner.y;
            return x >= 0 && y >= 0 && x < _plate.Width && y < _plate.Height;
        }

        private void Draw()
        {
            NativeArray<ushort> pixels = _image.GetPixelData<ushort>(0);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = 0;
            }

            if (_plate != null)
            {
                for (int y = 0; y < _plate.Height; y++)
                {
                    int row = _corner.x + ((_corner.y + y) * _image.width);
                    for (int x = 0; x < _plate.Width; x++)
                    {
                        pixels[row + x] = (ushort)_plate.Density(x, y, FromSlice, ToSlice);
                    }
                }
            }

            _image.Apply(updateMipmaps: false);
            ApplyProperties();
        }

        private void ApplyProperties()
        {
            _properties.SetTexture(ImageId, _image);
            _properties.SetFloat(DenseId, DensePerSlice * Mathf.Clamp(ToSlice - FromSlice, 1, SlicesForFullScale));
            _properties.SetFloat(PowerId, _power);
            _renderer.SetPropertyBlock(_properties);
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                Destroy(_image);
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_image);
                DestroyImmediate(_mesh);
            }
        }
    }
}
