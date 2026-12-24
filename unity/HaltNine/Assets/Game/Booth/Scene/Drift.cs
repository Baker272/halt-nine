#nullable enable
using Halt.Core.Voxels;
using HaltNine.Voxel;
using UnityEngine;
using UnityEngine.Rendering;

namespace HaltNine.Booth
{
    /// <summary>
    /// Small things that sink through the air, such as snow. One sheet of them is one mesh that slides
    /// down and starts again at the top, so any number of flakes costs two draw calls and no physics.
    /// </summary>
    internal sealed class Drift : MonoBehaviour
    {
        private const int Side = 128;
        private const int Depth = 4;

        private float _height;
        private float _speed;
        private float _sway;
        private float _start;
        private Vector3 _place;

        /// <param name="millimetres">The size of one flake. The sheet is 128 of them wide and high.</param>
        /// <param name="speed">In metres a second.</param>
        public static Drift Create(Shelf shelf, Transform parent, Vector3 middle, int millimetres, int flakes, string material, float speed, float sway, int seed)
        {
            var random = new System.Random(seed);
            byte id = shelf.Material(material);
            var sheet = new VoxelVolume(Side, Side, Depth);
            for (int i = 0; i < flakes; i++)
            {
                sheet[random.Next(Side), random.Next(Side), random.Next(Depth)] = id;
            }

            var holder = new GameObject("Drift");
            holder.transform.SetParent(parent, false);
            var drift = holder.AddComponent<Drift>();
            drift._height = Side * millimetres / 1000f;
            drift._speed = speed;
            drift._sway = sway;
            drift._start = (float)random.NextDouble() * 60f;
            drift._place = middle;
            var pivot = new Vector3(Side / 2f, Side / 2f, 0f);
            VoxelProp first = shelf.Put("Flakes", sheet, millimetres, pivot, holder.transform, Vector3.zero);
            first.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject second = Instantiate(first.gameObject, holder.transform);
            Destroy(second.GetComponent<VoxelProp>());
            second.transform.localPosition = new Vector3(0f, drift._height, 0f);
            drift.Move();
            return drift;
        }

        private void Update()
        {
            if (!Options.ReducedMotion)
            {
                Move();
            }
        }

        private void Move()
        {
            float time = _start + Time.time;
            float down = Mathf.Repeat(time * _speed, _height);
            transform.localPosition = _place + new Vector3(Mathf.Sin(time * 0.6f) * _sway, -down, 0f);
        }
    }
}
