#nullable enable
using System;
using System.IO;
using HaltNine.Voxel.Baked;
using NUnit.Framework;
using UnityEngine;

namespace HaltNine.Voxel.Tests
{
    /// <summary>
    /// The example in com.haltnine.film carries its own right answers. Both the C# lookup and the one
    /// in the shader have to find them.
    /// </summary>
    public sealed class BakedLightTests
    {
        private const string Example = "Packages/com.haltnine.film/Tests/Light/example";
        private const float Near = 0.01f;

        private BakedLight _light = null!;
        private Answer[] _answers = null!;
        private GameObject _booth = null!;

        [SetUp]
        public void Load()
        {
            string header = File.ReadAllText(Path.GetFullPath(Example + ".json"));
            _light = BakedLight.Read(header, File.ReadAllBytes(Path.GetFullPath(Example + ".bytes")));
            _answers = JsonUtility.FromJson<Answers>(header).answers;
            _booth = new GameObject("Booth");
            Assert.That(_answers.Length, Is.GreaterThan(5));
        }

        [TearDown]
        public void Unload()
        {
            _light.Dispose();
            UnityEngine.Object.DestroyImmediate(_booth);
        }

        [Test]
        public void TheLookupFindsEveryAnswer()
        {
            foreach (Answer answer in _answers)
            {
                AssertNear(_light.Sample(BakedLight.Layer.Lamp, ToVector(answer.spot), ToVector(answer.normal)), answer.lamp, answer.where);
                AssertNear(_light.Sample(BakedLight.Layer.Still, ToVector(answer.spot), ToVector(answer.normal)), answer.still, answer.where);
            }
        }

        [Test]
        public void TheShaderFindsEveryAnswerToo()
        {
            _light.Show(_booth.transform);
            foreach (Answer answer in _answers)
            {
                AssertNear(Ask(0, ToVector(answer.spot), ToVector(answer.normal)), answer.lamp, answer.where);
                AssertNear(Ask(1, ToVector(answer.spot), ToVector(answer.normal)), answer.still, answer.where);
            }
        }

        [Test]
        public void TheRoomLightAddsBothLayersAndFadesOutFarAway()
        {
            var flat = new Vector3(0.5f, 0.25f, 0.125f);
            Vector3 spot = Vector3.Lerp(_light.Low, _light.High, 0.5f);
            AssertSame(Ask(2, spot, Vector3.up), flat, "Without baked light the flat light counts.");

            var holder = new GameObject("Lamp");
            var lamp = holder.AddComponent<Light>();
            lamp.color = Color.white;
            lamp.intensity = 2f;

            // The booth stands somewhere else and is turned, so spots and normals have to be turned back.
            _booth.transform.SetPositionAndRotation(new Vector3(4f, 1f, -2f), Quaternion.Euler(0f, 90f, 0f));
            _light.Show(_booth.transform);
            BakedLight.SetStrength(lamp, Color.white, 3f);
            Vector3 expected = (_light.Sample(BakedLight.Layer.Lamp, spot, Vector3.right) * 2f)
                + (_light.Sample(BakedLight.Layer.Still, spot, Vector3.right) * 3f);
            AssertSame(Ask(2, _booth.transform.TransformPoint(spot), _booth.transform.TransformDirection(Vector3.right)), expected, "both layers");
            Vector3 onlyCold = _light.Sample(BakedLight.Layer.Still, spot, Vector3.right) * 3f;
            AssertSame(Ask(2, _booth.transform.TransformPoint(spot), _booth.transform.TransformDirection(Vector3.right), lampShare: 0f), onlyCold, "without the lamp");
            AssertSame(Ask(2, _booth.transform.TransformPoint(_light.High + (Vector3.one * 2f)), Vector3.up), flat, "far away");

            holder.SetActive(false);
            BakedLight.SetStrength(lamp, Color.white, 0f);
            AssertSame(Ask(2, _booth.transform.TransformPoint(spot), Vector3.up), Vector3.zero, "lamp out, no dusk");
            BakedLight.Hide();
            AssertSame(Ask(2, spot, Vector3.up), flat, "hidden again");
            UnityEngine.Object.DestroyImmediate(holder);
        }

        [Test]
        public void TheColdLightPassesFromOneBakeToAnother()
        {
            // The same file with its layers called the other way round, so that its cold light is another one.
            string header = File.ReadAllText(Path.GetFullPath(Example + ".json"));
            byte[] data = File.ReadAllBytes(Path.GetFullPath(Example + ".bytes"));
            using BakedLight other = BakedLight.Read(header.Replace("[\"lamp\", \"still\"]", "[\"still\", \"lamp\"]"), data);
            _light.Show(_booth.transform);
            foreach (float part in new[] { 0f, 0.25f, 1f })
            {
                _light.ShowStill(_light, other, part);
                foreach (Answer answer in _answers)
                {
                    Vector3 expected = Vector3.Lerp(ToVector(answer.still), ToVector(answer.lamp), part);
                    AssertSame(Ask(1, ToVector(answer.spot), ToVector(answer.normal)), expected, answer.where + " at " + part);
                    AssertNear(Ask(0, ToVector(answer.spot), ToVector(answer.normal)), answer.lamp, "the lamp stays");
                }
            }

            using BakedLight? booth = BakedLight.Load("HaltLight/booth");
            Assert.Throws<ArgumentException>(() => _light.ShowStill(_light, booth!, 0.5f), "another box");
            Assert.Throws<InvalidOperationException>(() => other.ShowStill(other, _light, 0.5f), "not the light that is shown");
        }

        [Test]
        public void AllTimesOfDayShareOneBoxAndOneLamp()
        {
            using BakedLight? day = BakedLight.Load("HaltLight/booth");
            day!.Show(_booth.transform);
            foreach (string time in new[] { "HaltLight/dawn", "HaltLight/evening" })
            {
                using BakedLight? other = BakedLight.Load(time);
                Assert.That(other, Is.Not.Null, time);
                Assert.DoesNotThrow(() => day.ShowStill(day, other!, 0.5f), time);
                var desk = new Vector3(0.3f, 0f, -0.1f);
                Assert.That(other!.Sample(BakedLight.Layer.Lamp, desk, Vector3.up), Is.EqualTo(day.Sample(BakedLight.Layer.Lamp, desk, Vector3.up)), time);
                Assert.That(other.Sample(BakedLight.Layer.Still, desk, Vector3.up), Is.Not.EqualTo(day.Sample(BakedLight.Layer.Still, desk, Vector3.up)), time);
            }
        }

        [Test]
        public void TheBoothsOwnLightLoads()
        {
            using BakedLight? booth = BakedLight.Load("HaltLight/booth");
            Assert.That(booth, Is.Not.Null);
            Vector3 onDesk = booth!.Sample(BakedLight.Layer.Lamp, new Vector3(0.3f, 0f, -0.1f), Vector3.up);
            Vector3 farWall = booth.Sample(BakedLight.Layer.Lamp, new Vector3(-1.5f, 1.5f, 0.2f), Vector3.back);
            Assert.That(onDesk.magnitude + farWall.magnitude, Is.GreaterThan(0f));
            Assert.That(BakedLight.Load("HaltLight/nothing"), Is.Null);
        }

        [Test]
        public void DamagedFilesAreRefused()
        {
            string header = File.ReadAllText(Path.GetFullPath(Example + ".json"));
            byte[] data = File.ReadAllBytes(Path.GetFullPath(Example + ".bytes"));
            Assert.Throws<FormatException>(() => BakedLight.Read(header, new byte[data.Length - 4]));
            Assert.Throws<FormatException>(() => BakedLight.Read(header.Replace("\"version\": 1", "\"version\": 2"), data));
            Assert.Throws<FormatException>(() => BakedLight.Read(header.Replace("\"still\"", "\"other\""), data));
            Assert.Throws<FormatException>(() => BakedLight.Read("{\"version\": 1}", data));
        }

        /// <summary>Runs the shader for one pixel. 0 is the lamp layer, 1 the still one, 2 all of the room light.</summary>
        private static Vector3 Ask(int what, Vector3 spot, Vector3 normal, float lampShare = 1f)
        {
            var material = new Material(Shader.Find("Hidden/Halt Nine/Baked Light Probe"));
            material.SetVector("_Spot", spot);
            material.SetVector("_Normal", normal);
            material.SetFloat("_Answer", what);
            material.SetFloat("_LampShare", lampShare);
            var target = new RenderTexture(1, 1, 0, RenderTextureFormat.ARGBFloat);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            material.SetPass(0);
            Graphics.DrawProceduralNow(MeshTopology.Triangles, 3);
            var read = new Texture2D(1, 1, TextureFormat.RGBAFloat, false);
            read.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
            Color found = read.GetPixel(0, 0);
            RenderTexture.active = before;
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(read);
            UnityEngine.Object.DestroyImmediate(material);
            return new Vector3(found.r, found.g, found.b);
        }

        private static void AssertNear(Vector3 found, float[] expected, string where) => AssertSame(found, ToVector(expected), where);

        private static void AssertSame(Vector3 found, Vector3 expected, string where)
        {
            for (int i = 0; i < 3; i++)
            {
                Assert.That(found[i], Is.EqualTo(expected[i]).Within(Near), $"{where}: {found:0.0000} instead of {expected:0.0000}");
            }
        }

        private static Vector3 ToVector(float[] numbers) => new Vector3(numbers[0], numbers[1], numbers[2]);

#pragma warning disable CS0649, CS8618
        [Serializable]
        private sealed class Answers
        {
            public Answer[] answers;
        }

        [Serializable]
        private sealed class Answer
        {
            public string where;
            public float[] spot;
            public float[] normal;
            public float[] lamp;
            public float[] still;
        }
#pragma warning restore CS0649, CS8618
    }
}
