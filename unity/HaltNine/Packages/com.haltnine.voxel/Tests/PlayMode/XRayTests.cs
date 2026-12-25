#nullable enable
using System.Collections;
using System.Linq;
using Halt.Core.Voxels;
using HaltNine.Voxel.Look;
using HaltNine.Voxel.Rigs;
using HaltNine.Voxel.XRay;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.TestTools;

namespace HaltNine.Voxel.Tests
{
    /// <summary>The glass may only colour what the core worked out.</summary>
    public sealed class XRayTests
    {
        private const int GlassWidth = 96;
        private const int GlassHeight = 74;

        [UnitySetUp]
        public IEnumerator StartInAnEmptyScene() => TestDesk.ClearScene();

        [UnityTest]
        public IEnumerator TheImageHoldsExactlyWhatTheCoreSays()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            var plate = new XRayPlate(PackedBag(desk), desk.Content.Rules.Materials);
            XRayGlass glass = XRayGlass.Create(GlassWidth, GlassHeight, TestDesk.Metres, desk.Look.XRayMaterial, desk.Root);
            glass.Show(plate);
            foreach ((int from, int to) in new[] { (0, plate.Slices), (3, 9), (20, 21) })
            {
                glass.ShowSlices(from, to);
                var block = new MaterialPropertyBlock();
                glass.GetComponent<MeshRenderer>().GetPropertyBlock(block);
                NativeArray<ushort> pixels = ((Texture2D)block.GetTexture("_Image")).GetPixelData<ushort>(0);
                Assert.That(pixels.Length, Is.EqualTo(plate.Width * plate.Height), "one pixel for every voxel");
                for (int y = 0; y < plate.Height; y++)
                {
                    for (int x = 0; x < plate.Width; x++)
                    {
                        int expected = plate.Density(x, y, from, to);
                        if (pixels[x + (y * plate.Width)] != expected)
                        {
                            Assert.Fail($"Slices {from} to {to}, pixel {x} {y}: {pixels[x + (y * plate.Width)]} instead of {expected}.");
                        }
                    }
                }
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator DenserIsAlwaysDrawnDifferently()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            string[] materials = { "wool_steel_blue", "paper", "leather_oxblood", "wood", "tin", "brass" };
            var steps = new VoxelVolume(materials.Length * 8, 8, 10);
            for (int i = 0; i < materials.Length; i++)
            {
                steps.Fill(new VoxelBox(i * 8, 0, 0, (i + 1) * 8, 8, 10), desk.Content.Rules.Materials.ByKey(materials[i]).Id);
            }

            XRayGlass glass = XRayGlass.Create(steps.SizeX, 8, TestDesk.Metres, desk.Look.XRayMaterial, desk.Root);
            glass.Show(new XRayPlate(steps, desk.Content.Rules.Materials));
            var middle = new Vector3(steps.SizeX, 8f) * TestDesk.Metres / 2f;
            desk.LookFrom(middle + new Vector3(0f, 0f, -0.6f), middle);
            yield return null;
            Texture2D image = desk.Photograph(900, 600);
            Color last = Color.clear;
            string all = "";
            for (int i = 0; i < materials.Length; i++)
            {
                Vector3 place = desk.Camera.WorldToViewportPoint(glass.transform.TransformPoint(glass.PlaceOf((i * 8) + 4.1f, 4.1f)));
                Color seen = image.GetPixel((int)(place.x * 900), (int)(place.y * 600));
                all += $" {materials[i]} #{ColorUtility.ToHtmlStringRGB(seen)}";
                float change = Mathf.Abs(seen.r - last.r) + Mathf.Abs(seen.g - last.g) + Mathf.Abs(seen.b - last.b);

                // 20 of 255 steps, added up over the three colours. Wool and paper are the closest pair.
                Assert.That(change, Is.GreaterThan(20f / 255f), all);
                last = seen;
            }

            Debug.Log("MEASURED plate colours:" + all);
            Object.Destroy(image);
        }

        [UnityTest]
        public IEnumerator EveryBagFillsTheGlassAndATapFindsTheRightVoxel()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);
            XRayGlass glass = XRayGlass.Create(GlassWidth, GlassHeight, TestDesk.Metres, desk.Look.XRayMaterial, desk.Root);
            Vector2 size = new Vector2(GlassWidth, GlassHeight) * TestDesk.Metres;
            var light = glass.GetComponentInChildren<Light>();
            float spill = light.intensity;
            foreach (string bag in new[] { "suitcase_oxblood", "doctor_bag", "instrument_case" })
            {
                var plate = new XRayPlate(desk.Model(bag).Volume, desk.Content.Rules.Materials);
                glass.Show(plate);
                Vector3 low = glass.PlaceOf(0f, 0f);
                Vector3 high = glass.PlaceOf(plate.Width, plate.Height);
                float filled = Mathf.Max((high.x - low.x) / size.x, (high.y - low.y) / size.y);
                Assert.That(filled, Is.EqualTo(0.9f).Within(0.001f), bag);
                Assert.That(low.x >= 0f && low.y >= 0f && high.x <= size.x && high.y <= size.y, bag + " stays on the glass");
                foreach ((int x, int y) in new[] { (0, 0), (plate.Width / 3, plate.Height / 2), (plate.Width - 1, plate.Height - 1) })
                {
                    Vector3 at = glass.transform.TransformPoint(glass.PlaceOf(x + 0.5f, y + 0.5f));
                    Assert.That(glass.TryHit(new Ray(at - glass.transform.forward, glass.transform.forward), out int foundX, out int foundY), bag);
                    Assert.That((foundX, foundY), Is.EqualTo((x, y)), bag);
                }

                Vector3 beside = glass.transform.TransformPoint(glass.PlaceOf(-0.5f, 0.5f));
                Assert.That(glass.TryHit(new Ray(beside - glass.transform.forward, glass.transform.forward), out _, out _), Is.False, bag);
                Assert.That(light.intensity, Is.EqualTo(spill), "the light on the cabinet is the same for every bag");
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator EmptyGlassLooksTheSameBesideThePlateAndOnIt()
        {
            using var desk = new TestDesk(QualityPreset.Mac, withCounter: false);

            // Air all around one piece of cloth, so that the edge of the plate lies where nothing is.
            var volume = new VoxelVolume(40, 40, 8);
            volume.Fill(new VoxelBox(16, 16, 0, 24, 24, 8), desk.Content.Rules.Materials.ByKey("wool_steel_blue").Id);
            XRayGlass glass = XRayGlass.Create(GlassWidth, GlassHeight, TestDesk.Metres, desk.Look.XRayMaterial, desk.Root);
            glass.Show(new XRayPlate(volume, desk.Content.Rules.Materials));
            Vector3 middle = glass.PlaceOf(20f, 20f);
            desk.LookFrom(middle + new Vector3(0f, 0f, -0.9f), middle);
            yield return null;
            Texture2D image = desk.Photograph(900, 600);
            Color inside = Around(1.5f);
            Color outside = Around(-1.5f);
            Color cloth = Around(20f);
            Debug.Log($"MEASURED empty glass: on the plate {inside}, beside it {outside}, cloth {cloth}");
            Assert.That(Difference(inside, outside), Is.LessThan(6f / 255f), "no line where the plate ends");
            Assert.That(inside.g, Is.GreaterThan(0.06f), "it glows a little");
            Assert.That(Difference(cloth, inside), Is.GreaterThan(20f / 255f), "and cloth still stands out");
            Object.Destroy(image);

            // The mean of a few pixels, because of the grain.
            Color Around(float x)
            {
                Vector3 place = desk.Camera.WorldToViewportPoint(glass.transform.TransformPoint(glass.PlaceOf(x, 20f)));
                Color sum = Color.clear;
                for (int i = -2; i <= 2; i++)
                {
                    for (int j = -2; j <= 2; j++)
                    {
                        sum += image.GetPixel((int)(place.x * 900) + i, (int)(place.y * 600) + j) / 25f;
                    }
                }

                return sum;
            }

            static float Difference(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
        }

        [UnityTest]
        public IEnumerator ShowsAPlateAtThreeSlices()
        {
            using var desk = new TestDesk(QualityPreset.Mac);
            RigView cabinet = RigView.Create(
                desk.Content.Rigs.Single(r => r.Id == "rig.booth_xray_cabinet"), desk.Palette, desk.Look.VoxelMaterial, desk.Root);
            cabinet.transform.localPosition = new Vector3(-0.35f, 0f, -0.08f);
            XRayGlass glass = XRayGlass.Create(GlassWidth, GlassHeight, TestDesk.Metres, desk.Look.XRayMaterial, cabinet.transform);
            glass.transform.localPosition = new Vector3(10f, 24f, 9.9f) * TestDesk.Metres;
            desk.LookFrom(new Vector3(0.05f, 0.42f, -1.75f), new Vector3(0f, 0.25f, 0f));
            desk.Save("xray-dark", 1252, 1128);

            VoxelVolume bag = PackedBag(desk);
            glass.Show(new XRayPlate(bag, desk.Content.Rules.Materials));
            yield return null;
            int step = 0;
            foreach ((int from, int to) in new[] { (0, bag.SizeZ), (3, 6), (12, 22) })
            {
                glass.ShowSlices(from, to);
                desk.Save("xray-inner-" + step, 2504, 2256);
                desk.Save("xray-mac-" + step, 2560, 1600);
                step++;
            }
        }

        [UnityTest]
        public IEnumerator ShowsAPassengerAndTheLever()
        {
            using var desk = new TestDesk(QualityPreset.Mac);
            RigView person = RigView.Create(desk.Content.Rigs.Single(r => r.Id == "rig.porter"), desk.Palette, desk.Look.VoxelMaterial, desk.Root);
            person.transform.localPosition = new Vector3(-0.42f, -0.82f, 0.32f);
            person.Hang(desk.Content.Rigs.Single(r => r.Id == "rig.face").Parts.Single(p => p.Name == "flat_cap"), "head");
            RigView lever = RigView.Create(desk.Content.Rigs.Single(r => r.Id == "rig.booth_lever"), desk.Palette, desk.Look.VoxelMaterial, desk.Root);
            lever.transform.localPosition = new Vector3(0.3f, 0f, -0.1f);
            desk.LookFrom(new Vector3(0f, 0.7f, -3.4f), new Vector3(0f, 0.38f, 0f));
            yield return null;
            desk.Save("rig-rest", 1252, 1128);
            person.Joint("head").TurnTo(new Vector3(-8f, 32f, 4f));
            person.Joint("arm_left").TurnTo(new Vector3(60f, 0f, -12f));
            person.Joint("torso").TurnTo(new Vector3(-6f, 0f, 3f));
            lever.Joint("arm").TurnTo(new Vector3(-25f, 0f, 0f));
            desk.Save("rig-moved", 1252, 1128);
        }

        private static VoxelVolume PackedBag(TestDesk desk)
        {
            VoxelVolume bag = desk.Model("suitcase_oxblood").Volume.Clone();
            bag.Place(desk.Model("folded_shirt").Volume, 8, 11, 8);
            bag.Place(desk.Model("book").Volume, 58, 11, 9);
            bag.Place(desk.Model("tinned_peaches").Volume, 74, 34, 10);

            // Something that should not be there, flat in the double front.
            VoxelVolume pistol = desk.Model("service_pistol").Volume;
            bag.Place(pistol, 22, 20, 3);
            return bag;
        }
    }
}
