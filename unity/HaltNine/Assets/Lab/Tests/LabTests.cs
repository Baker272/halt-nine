#nullable enable
using System.Collections;
using System.Linq;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Rigs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HaltNine.Lab.Tests
{
    /// <summary>Taps through the lab the way a finger would, without the measuring at the start.</summary>
    public sealed class LabTests
    {
        [UnityTest]
        public IEnumerator EveryStationAnswersATap()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Lab/VoxelLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#endif
            var lab = Object.FindAnyObjectByType<VoxelLab>();
            lab.StopAllCoroutines();
            yield return null;
            Camera camera = Camera.main!;

            var bag = new Vector2(Screen.width * 0.5f, camera.WorldToScreenPoint(new Vector3(0f, 0.2f, -0.05f)).y);
            lab.Tap(camera.ScreenPointToRay(bag), bag);
            yield return null;
            Assert.That(Object.FindObjectsByType<Piece>().Count(p => p.isActiveAndEnabled), Is.GreaterThan(3));

            var sign = new Vector2(Screen.width * 0.5f, Screen.height * 0.1f);
            lab.Tap(camera.ScreenPointToRay(sign), sign);
            yield return null;
            Assert.That(camera.transform.position.x, Is.EqualTo(4f).Within(0.01f), "The plate comes second.");
            lab.Tap(camera.ScreenPointToRay(sign), sign);
            yield return null;
            Assert.That(camera.transform.position.x, Is.EqualTo(8f).Within(0.01f), "The passenger and the lever come third.");

            RigView lever = Object.FindObjectsByType<RigView>().Single(r => r.name == "rig.booth_lever");
            Vector2 knob = camera.WorldToScreenPoint(lever.Joint("arm").transform.position);
            lab.Tap(camera.ScreenPointToRay(knob), knob);
            yield return null;
            yield return null;
            Assert.That(lever.Joint("arm").Turn.x, Is.LessThan(-1f), "The lever has to move.");
        }
    }
}
