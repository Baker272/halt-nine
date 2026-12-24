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
                int left = (GlassWidth - plate.Width) / 2;
                for (int y = 0; y < GlassHeight; y++)
                {
                    for (int x = 0; x < GlassWidth; x++)
                    {
                        bool inside = x >= left && x < left + plate.Width && y < plate.Height;
                        int expected = inside ? plate.Density(x - left, y, from, to) : 0;
                        if (pixels[x + (y * GlassWidth)] != expected)
                        {
                            Assert.Fail($"Slices {from} to {to}, pixel {x} {y}: {pixels[x + (y * GlassWidth)]} instead of {expected}.");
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
                Vector3 place = desk.Camera.WorldToViewportPoint(new Vector3((i * 8) + 4.1f, 4.1f) * TestDesk.Metres);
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
