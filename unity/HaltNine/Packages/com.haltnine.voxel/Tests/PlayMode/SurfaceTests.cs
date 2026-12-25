#nullable enable
using System.Collections;
using System.IO;
using System.Linq;
using Halt.Core.Voxels;
using HaltNine.Voxel.Baked;
using HaltNine.Voxel.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>
    /// Worn edges and fine patterns have to be seen, but quietly: nothing on a flat side may look like
    /// a thing. With HALT_FRAMES set to a folder this also writes the same picture without them, with
    /// worn edges, and with both.
    /// </summary>
    public sealed class SurfaceTests
    {
        private static readonly string[] Materials =
        {
            "wood", "wool_steel_blue", "brass", "paper", "leather_oxblood", "stone_dark", "lining_linen",
        };

        // The side of a swatch in voxels, and the size of its picture in pixels.
        private const int Side = 10;
        private const int Width = 2400;
        private const int Height = 600;

        private float _strengthBefore;

        [UnitySetUp]
        public IEnumerator StartInAnEmptyScene()
        {
            _strengthBefore = SurfaceDetail.Strength;
            return TestDesk.ClearScene();
        }

        [TearDown]
        public void PutBack() => SurfaceDetail.Strength = _strengthBefore;

        [UnityTest]
        public IEnumerator PatternsAreThereAndStayQuiet()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            GameObject shown = ShowSwatches(desk, Materials);
            yield return null;

            (Texture2D without, Texture2D with) = PhotographBoth(desk);
            desk.Save("surface-swatches", Width, Height);
            string all = "";
            bool good = true;
            for (int i = 0; i < Materials.Length; i++)
            {
                (float most, float shift) = Compare(desk, shown, i, without, with);
                all += $"\n{Materials[i],-18} most {most * 255f:0.0} steps of 255, average moved {shift * 255f:0.0}";
                good &= shift < 3f / 255f && most < 24f / 255f && most > 1f / 255f;
            }

            Object.Destroy(without);
            Object.Destroy(with);
            Debug.Log("MEASURED patterns:" + all);
            Assert.That(good, Is.True, all);
        }

        /// <summary>
        /// Glass hangs alone here. Beside other materials it also catches their glow, which changes a
        /// little with their patterns and says nothing about the glass.
        /// </summary>
        [UnityTest]
        public IEnumerator SmoothMaterialsHaveNoPattern()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            GameObject shown = ShowSwatches(desk, "flask_glass");
            yield return null;

            (Texture2D without, Texture2D with) = PhotographBoth(desk);
            SurfaceDetail.Strength = 0f;
            Texture2D again = desk.Photograph(Width, Height);
            float most = Compare(desk, shown, 0, without, with).Most;
            float drift = Compare(desk, shown, 0, without, again).Most;
            foreach (Texture2D image in new[] { without, with, again })
            {
                Object.Destroy(image);
            }

            string all = $"glass moved {most * 255f:0.0} steps of 255 with patterns on, and {drift * 255f:0.0} between two pictures without them";
            Debug.Log("MEASURED " + all);
            Assert.That(drift, Is.LessThan(0.5f / 255f), "The scene does not stand still, so this says nothing about patterns: " + all);
            Assert.That(most, Is.LessThan(0.5f / 255f), all);
        }

        /// <summary>One square of each material in a row, close enough to see every part of a pattern.</summary>
        private static GameObject ShowSwatches(TestDesk desk, params string[] materials)
        {
            var board = new VoxelVolume(materials.Length * Side, Side, 3);
            for (int i = 0; i < materials.Length; i++)
            {
                board.Fill(new VoxelBox(i * Side, 0, 0, (i + 1) * Side, Side, 3), desk.Content.Rules.Materials.ByKey(materials[i]).Id);
            }

            GameObject shown = desk.Show(board, new Vector3(board.SizeX / 2f, board.SizeY / 2f, 0f));
            shown.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            desk.LookFrom(new Vector3(0f, 0.15f, -0.24f), new Vector3(0f, 0.15f, 0f));
            return shown;
        }

        /// <summary>The same picture without and with patterns.</summary>
        private static (Texture2D Without, Texture2D With) PhotographBoth(TestDesk desk)
        {
            // The first picture of a new scene may differ from all later ones, so it does not count.
            SurfaceDetail.Strength = 0f;
            Object.Destroy(desk.Photograph(Width, Height));
            Texture2D without = desk.Photograph(Width, Height);
            SurfaceDetail.Strength = 1f;
            return (without, desk.Photograph(Width, Height));
        }

        /// <summary>The largest change of a pixel in the middle of a swatch, away from its edges, and the change of the average.</summary>
        private static (float Most, float Shift) Compare(TestDesk desk, GameObject shown, int swatch, Texture2D one, Texture2D other)
        {
            Vector3 low = PixelOf(desk, shown, new Vector3((swatch * Side) + 3, 3, 0));
            Vector3 high = PixelOf(desk, shown, new Vector3((swatch * Side) + 7, 7, 0));
            float sumOne = 0f, sumOther = 0f, most = 0f;
            int count = 0;
            for (int x = (int)(low.x * Width); x < (int)(high.x * Width); x++)
            {
                for (int y = (int)(low.y * Height); y < (int)(high.y * Height); y++)
                {
                    float a = one.GetPixel(x, y).grayscale;
                    float b = other.GetPixel(x, y).grayscale;
                    sumOne += a;
                    sumOther += b;
                    most = Mathf.Max(most, Mathf.Abs(b - a));
                    count++;
                }
            }

            Assert.That(count, Is.GreaterThan(100), "The swatch is not in the picture.");
            return (most, Mathf.Abs(sumOther - sumOne) / count);
        }

        [UnityTest]
        public IEnumerator EdgesThatStickOutAreLighterThanTheMiddle()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            SurfaceDetail.Strength = 0f;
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
        public IEnumerator PhoneBatteryGoesWithoutPatterns()
        {
            int before = QualitySettings.GetQualityLevel();
            if (!QualityPresets.TryApply(QualityPreset.PhoneBattery))
            {
                Assert.Ignore("This platform has no Phone Battery.");
            }

            yield return null;
            float battery = SurfaceDetail.Strength;
            QualityPresets.TryApply(QualityPreset.PhonePretty);
            yield return null;
            float pretty = SurfaceDetail.Strength;
            QualitySettings.SetQualityLevel(before, true);
            Assert.That((battery, pretty), Is.EqualTo((0f, 1f)));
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

            SurfaceDetail.Strength = 0f;
            desk.Save("surface-0-before", 1600, 1200);
            foreach (MeshRenderer one in renderers.Where(r => r.sharedMaterial == plain))
            {
                one.sharedMaterial = worn;
            }

            desk.Save("surface-1-worn", 1600, 1200);
            SurfaceDetail.Strength = 1f;
            desk.Save("surface-2-detail", 1600, 1200);
            Object.Destroy(plain);
        }

        [UnityTest]
        public IEnumerator BakedLightReachesTheDeskAndGoesAgain()
        {
            using var desk = new TestDesk(QualityPreset.Mac);
            desk.Stand("suitcase_oxblood", new Vector3(-0.12f, 0f, 0.02f), 18f);
            desk.LookFrom(new Vector3(0.12f, 0.55f, -1.3f), new Vector3(0.06f, 0.1f, 0f));
            yield return null;
            Texture2D flat = desk.Photograph(800, 600);

            // The example is loud on purpose: every point has another colour. Only that it arrives counts here.
            const string Example = "Packages/com.haltnine.film/Tests/Light/example";
            using BakedLight light = BakedLight.Read(File.ReadAllText(Path.GetFullPath(Example + ".json")), File.ReadAllBytes(Path.GetFullPath(Example + ".bytes")));
            Light lamp = desk.Root.GetComponentsInChildren<Light>().First(l => l.type == LightType.Spot);
            light.Show(desk.Root);
            BakedLight.SetStrength(lamp, Color.white, 0.2f);
            Texture2D baked = desk.Photograph(800, 600);
            desk.Save("baked-example", 1600, 1200);
            BakedLight.Hide();
            Texture2D again = desk.Photograph(800, 600);

            float changed = Difference(flat, baked);
            float left = Difference(flat, again);
            foreach (Texture2D image in new[] { flat, baked, again })
            {
                Object.Destroy(image);
            }

            Debug.Log($"MEASURED baked light moves a pixel by {changed * 255f:0.0} of 255 steps on average, {left * 255f:0.0} after it is hidden");
            Assert.That(changed, Is.GreaterThan(3f / 255f));
            Assert.That(left, Is.LessThan(0.5f / 255f));
        }

        [UnityTest]
        public IEnumerator OneThingCanSkipTheBouncedLampLight()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            var block = new VoxelVolume(20, 20, 6);
            block.Fill(block.Bounds, desk.Content.Rules.Materials.ByKey("paper").Id);
            GameObject skips = desk.Show(block, new Vector3(10f, 0f, 3f));
            GameObject other = desk.Show(block, new Vector3(10f, 0f, 3f));
            skips.transform.localPosition = new Vector3(-0.1f, 0.1f, 0f);
            other.transform.localPosition = new Vector3(0.1f, 0.1f, 0f);
            desk.LookFrom(new Vector3(0f, 0.15f, -0.9f), new Vector3(0f, 0.15f, 0f));

            const string Example = "Packages/com.haltnine.film/Tests/Light/example";
            using BakedLight light = BakedLight.Read(File.ReadAllText(Path.GetFullPath(Example + ".json")), File.ReadAllBytes(Path.GetFullPath(Example + ".bytes")));
            Light lamp = desk.Root.GetComponentsInChildren<Light>().First(l => l.type == LightType.Spot);
            light.Show(desk.Root);
            BakedLight.SetStrength(lamp, Color.white, 0.1f);
            yield return null;

            var middle = new Vector3(10f, 10f, 0f);
            Vector3 left = PixelOf(desk, skips, middle), right = PixelOf(desk, other, middle);
            Texture2D before = desk.Photograph(800, 600);
            Renderer renderer = skips.GetComponent<Renderer>();
            BakedLight.SkipLamp(renderer);
            Texture2D without = desk.Photograph(800, 600);
            BakedLight.SkipLamp(renderer, false);
            Texture2D again = desk.Photograph(800, 600);
            float darker = Brightness(before, left) - Brightness(without, left);
            float otherMoved = Mathf.Abs(Brightness(before, right) - Brightness(without, right));
            float back = Mathf.Abs(Brightness(before, left) - Brightness(again, left));
            foreach (Texture2D image in new[] { before, without, again })
            {
                Object.Destroy(image);
            }

            Debug.Log($"MEASURED without the bounced lamp light {darker * 255f:0.0} steps darker, the thing beside it moved {otherMoved * 255f:0.0}");
            Assert.That(darker, Is.GreaterThan(4f / 255f));
            Assert.That(otherMoved, Is.LessThan(1.5f / 255f));
            Assert.That(back, Is.LessThan(1.5f / 255f));
        }

        private static float Difference(Texture2D one, Texture2D other)
        {
            Color32[] a = one.GetPixels32();
            Color32[] b = other.GetPixels32();
            long sum = 0;
            for (int i = 0; i < a.Length; i++)
            {
                sum += Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b);
            }

            return sum / (a.Length * 3f * 255f);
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
