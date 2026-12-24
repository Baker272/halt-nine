#nullable enable
using System.Collections;
using Halt.Core.Voxels;
using HaltNine.Voxel.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>
    /// The booth light has to show things as they are: colours like the material table, and no side
    /// of a bag too dark to read. With HALT_FRAMES set to a folder it also writes images there.
    /// </summary>
    public sealed class LookTests
    {
        private static readonly string[] Swatches =
        {
            "leather_oxblood", "leather_strap", "lining_linen", "wood", "paper", "wool_steel_blue",
            "book_cloth_verdigris", "cotton_ochre", "boot_leather", "leather_pine", "velvet_plum", "wool_rose",
        };

        [UnitySetUp]
        public IEnumerator StartInAnEmptyScene() => TestDesk.ClearScene();

        [UnityTest]
        public IEnumerator ColoursUnderTheLampReadLikeTheTable()
        {
            using var desk = new TestDesk(QualityPreset.PhonePretty, withCounter: false);
            const int Side = 14;
            var board = new VoxelVolume(Swatches.Length * Side, Side, 2);
            for (int i = 0; i < Swatches.Length; i++)
            {
                board.Fill(new VoxelBox(i * Side, 0, 0, (i + 1) * Side, Side, 2), desk.Content.Rules.Materials.ByKey(Swatches[i]).Id);
            }

            GameObject shown = desk.Show(board, new Vector3(board.SizeX / 2f, board.SizeY / 2f, 1f));
            shown.transform.localPosition = new Vector3(0f, 0.15f, -0.08f);
            desk.LookFrom(new Vector3(0f, 0.45f, -1.9f), shown.transform.position);
            yield return null;

            Texture2D image = desk.Photograph(1200, 300);
            string report = "";
            bool good = true;
            for (int i = 0; i < Swatches.Length; i++)
            {
                Vector3 middle = shown.transform.TransformPoint(((i + 0.5f) * Side - (board.SizeX / 2f)) * TestDesk.Metres, 0f, -TestDesk.Metres);
                Vector3 pixel = desk.Camera.WorldToViewportPoint(middle);
                Color seen = image.GetPixel((int)(pixel.x * image.width), (int)(pixel.y * image.height));
                Rgb table = desk.Content.Rules.Materials.ByKey(Swatches[i]).Middle;
                Color wanted = new Color32(table.Red, table.Green, table.Blue, 255);
                Vector3 seenLab = ToLab(seen);
                Vector3 wantedLab = ToLab(wanted);
                float chroma = new Vector2(wantedLab.y, wantedLab.z).magnitude;
                float hue = chroma < 12f ? 0f : Mathf.Abs(Mathf.DeltaAngle(
                    Mathf.Atan2(seenLab.z, seenLab.y) * Mathf.Rad2Deg, Mathf.Atan2(wantedLab.z, wantedLab.y) * Mathf.Rad2Deg));
                float lightness = seenLab.x - wantedLab.x;
                report += $"\n{Swatches[i],-22} wanted #{ColorUtility.ToHtmlStringRGB(wanted)} seen #{ColorUtility.ToHtmlStringRGB(seen)} hue off {hue:0} lightness off {lightness:+0;-0} distance {Vector3.Distance(seenLab, wantedLab):0}";
                good &= hue < 25f && Mathf.Abs(lightness) < 15f;
            }

            Object.Destroy(image);
            desk.Save("swatches", 1200, 300);
            Debug.Log("COLOURS" + report);
            Assert.That(good, Is.True, report);
        }

        [UnityTest]
        public IEnumerator EverySideOfABagCanBeRead()
        {
            foreach (QualityPreset preset in new[] { QualityPreset.PhonePretty, QualityPreset.Mac })
            {
                string name = QualityPresets.Names[(int)preset];
                using var desk = new TestDesk(preset);
                yield return null;
                float darkest = 100f;
                for (int turn = 0; turn < 360; turn += 45)
                {
                    GameObject bag = desk.Stand("suitcase_oxblood", Vector3.zero, turn);
                    desk.LookFrom(new Vector3(0f, 0.55f, -1.55f), new Vector3(0f, 0.12f, 0f));
                    yield return null;
                    Texture2D image = desk.Photograph(400, 300);
                    float sum = 0f;
                    for (int x = 180; x < 220; x++)
                    {
                        for (int y = 135; y < 165; y++)
                        {
                            sum += ToLab(image.GetPixel(x, y)).x;
                        }
                    }

                    darkest = Mathf.Min(darkest, sum / 1200f);
                    desk.Save($"bag-{name.Replace(' ', '-')}-{turn:000}", 1000, 750);
                    Object.Destroy(image);
                    Object.Destroy(bag);
                }

                Debug.Log($"DARKEST side of the oxblood bag, {name}: lightness {darkest:0}");

                // Oxblood itself has a lightness of 26. The phone showed 5 at Gate 0.
                Assert.That(darkest, Is.GreaterThan(14f), name);
            }
        }

        private static Vector3 ToLab(Color colour)
        {
            Color c = colour.linear;
            float x = F(((0.4124f * c.r) + (0.3576f * c.g) + (0.1805f * c.b)) / 0.9505f);
            float y = F((0.2126f * c.r) + (0.7152f * c.g) + (0.0722f * c.b));
            float z = F(((0.0193f * c.r) + (0.1192f * c.g) + (0.9505f * c.b)) / 1.089f);
            return new Vector3((116f * y) - 16f, 500f * (x - y), 200f * (y - z));

            static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : (7.787f * t) + (16f / 116f);
        }
    }
}
