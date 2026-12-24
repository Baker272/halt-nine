#nullable enable
using System.Collections;
using System.Linq;
using Halt.Core.Voxels;
using HaltNine.Voxel.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>
    /// Edges that stick out are worn lighter. With HALT_FRAMES set to a folder this also writes the
    /// same picture with and without.
    /// </summary>
    public sealed class SurfaceTests
    {
        [UnitySetUp]
        public IEnumerator StartInAnEmptyScene() => TestDesk.ClearScene();

        [UnityTest]
        public IEnumerator EdgesThatStickOutAreLighterThanTheMiddle()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            var block = new VoxelVolume(30, 20, 6);
            block.Fill(block.Bounds, desk.Content.Rules.Materials.ByKey("leather_oxblood").Id);
            GameObject shown = desk.Show(block, new Vector3(15f, 10f, 0f));
            shown.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            desk.LookFrom(new Vector3(0f, 0.15f, -0.6f), new Vector3(0f, 0.15f, 0f));
            yield return null;
            Texture2D image = desk.Photograph(1200, 1000);
            float middle = Brightness(image, PixelOf(desk, shown, new Vector3(15f, 10f, 0f)));
            float inside = Brightness(image, PixelOf(desk, shown, new Vector3(15f, 18.7f, 0f)));
            float edge = Brightness(image, PixelOf(desk, shown, new Vector3(15f, 19.8f, 0f)));
            Object.Destroy(image);
            Debug.Log($"MEASURED edge {edge * 255f:0} against {inside * 255f:0} one voxel in and {middle * 255f:0} in the middle");
            Assert.That(edge, Is.GreaterThan(inside * 1.12f));
            Assert.That(Mathf.Abs(inside - middle), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator ShowsTheSameDeskWithAndWithout()
        {
            using var desk = new TestDesk(QualityPreset.Mac);
            desk.Stand("suitcase_oxblood", new Vector3(-0.12f, 0f, 0.02f), 18f);
            desk.Stand("booth_stamp_pass", new Vector3(0.26f, 0f, -0.04f), -10f);
            desk.Stand("loaf", new Vector3(0.42f, 0f, 0.02f), 25f);
            desk.Stand("alarm_clock", new Vector3(0.16f, 0f, 0.05f), -20f);
            desk.LookFrom(new Vector3(0.12f, 0.55f, -1.3f), new Vector3(0.06f, 0.1f, 0f));
            yield return null;

            Material worn = desk.Look.VoxelMaterial;
            var plain = new Material(worn);
            plain.SetFloat("_Wear", 0f);
            MeshRenderer[] renderers = desk.Root.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer one in renderers.Where(r => r.sharedMaterial == worn))
            {
                one.sharedMaterial = plain;
            }

            desk.Save("surface-0-before", 1600, 1200);
            foreach (MeshRenderer one in renderers.Where(r => r.sharedMaterial == plain))
            {
                one.sharedMaterial = worn;
            }

            desk.Save("surface-1-worn", 1600, 1200);
            Object.Destroy(plain);
        }

        private static float Brightness(Texture2D image, Vector3 at) =>
            image.GetPixel((int)(at.x * image.width), (int)(at.y * image.height)).grayscale;

        private static Vector3 PixelOf(TestDesk desk, GameObject shown, Vector3 voxel)
        {
            Vector3 pivot = shown.GetComponent<MeshFilter>().sharedMesh.bounds.min / TestDesk.Metres;
            return desk.Camera.WorldToViewportPoint(shown.transform.TransformPoint((voxel + pivot) * TestDesk.Metres));
        }
    }
}
