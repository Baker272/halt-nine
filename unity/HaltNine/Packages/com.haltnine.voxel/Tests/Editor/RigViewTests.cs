#nullable enable
using System.IO;
using System.Linq;
using Halt.Content;
using HaltNine.Voxel.Rigs;
using NUnit.Framework;
using UnityEngine;

namespace HaltNine.Voxel.Tests
{
    /// <summary>Rigs have to be put together the way docs/CORE.md describes them.</summary>
    public sealed class RigViewTests
    {
        private GameContent _content = null!;
        private VoxelPalette _palette = null!;

        [OneTimeSetUp]
        public void LoadContent()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "content"));
            _content = ContentLoader.Load(ContentPack.ReadFolder(folder));
            _palette = new VoxelPalette(_content.Rules.Materials);
        }

        [OneTimeTearDown]
        public void Dispose() => _palette.Dispose();

        [Test]
        public void EveryPartSitsWhereTheRigSays()
        {
            foreach (RigDefinition rig in _content.Rigs)
            {
                RigView view = RigView.Create(rig, _palette, null!, null);
                foreach (RigPart part in rig.Parts)
                {
                    RigJoint joint = view.Joint(part.Name);
                    float metres = part.Model.VoxelMillimetres / 1000f;
                    Vector3 expected = part.Parent < 0
                        ? Vector3.zero
                        : view.Joint(rig.Parts[part.Parent].Name).ToScene(Vector3.zero) + (new Vector3(
                            part.Joint.X - part.Pivot.X, part.Joint.Y - part.Pivot.Y, part.Joint.Z - part.Pivot.Z) * metres);
                    Assert.That(Vector3.Distance(joint.ToScene(Vector3.zero), expected), Is.LessThan(0.0001f), rig.Id + " " + part.Name);
                }

                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void PartsTurnAroundTheirPivotAndStopAtTheirLimits()
        {
            RigDefinition lever = _content.Rigs.Single(r => r.Id == "rig.booth_lever");
            RigView view = RigView.Create(lever, _palette, null!, null);
            RigJoint arm = view.Joint("arm");
            Vector3 pivot = arm.ToScene(arm.Pivot);
            Vector3 top = arm.Pivot + (Vector3.up * 30f);
            float before = arm.ToScene(top).z;
            arm.TurnTo(new Vector3(90f, 40f, 0f));
            Assert.That(arm.Turn, Is.EqualTo(new Vector3(25f, 0f, 0f)));
            Assert.That(Vector3.Distance(arm.ToScene(arm.Pivot), pivot), Is.LessThan(0.0001f));
            Assert.That(arm.ToScene(top).z, Is.GreaterThan(before), "Positive X tips the top away from the viewer.");
            Object.DestroyImmediate(view.gameObject);
        }

        [Test]
        public void EveryHatFitsOnEveryHead()
        {
            RigDefinition face = _content.Rigs.Single(r => r.Id == "rig.face");
            foreach (RigDefinition body in _content.Rigs.Where(r => r != face && r.Parts.Any(p => p.Name == "head")))
            {
                foreach (RigPart part in face.Parts.Where(p => p.Parent >= 0))
                {
                    RigView view = RigView.Create(body, _palette, null!, null);
                    RigJoint hung = view.Hang(part, "head");
                    Assert.That(hung.transform.parent, Is.EqualTo(view.Joint("head").transform));
                    var joint = new Vector3(part.Joint.X, part.Joint.Y, part.Joint.Z);
                    Assert.That(Vector3.Distance(hung.transform.position, view.Joint("head").ToScene(joint)), Is.LessThan(0.0001f));
                    Object.DestroyImmediate(view.gameObject);
                }
            }
        }
    }
}
