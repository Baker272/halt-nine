#nullable enable
using System.Collections;
using HaltNine.Booth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Whoever works on this computer never hears a test, and no sound outlives its scene.</summary>
public sealed class QuietTests
{
    [Test]
    public void NothingIsHeardInTheEditor() => Assert.That(AudioListener.volume, Is.Zero);

    [UnityTest]
    public IEnumerator NoSoundOutlivesTheBooth()
    {
        Options.KeepInMemory();
        yield return new Rehearsal().Open(21);
        yield return new WaitForSeconds(0.5f);
        Assert.That(AudioListener.volume, Is.Zero, "The booth must not turn the sound back on.");
        Assert.That(Loops(), Is.Not.Zero, "The room should have its loops.");

        Scene empty = SceneManager.CreateScene("Empty");
        Scene booth = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(empty);
        yield return SceneManager.UnloadSceneAsync(booth);
        yield return null;
        Options.KeepInMemory(false);
        Assert.That(Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include), Is.Empty);
    }

    private static int Loops()
    {
        int loops = 0;
        foreach (AudioSource source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
        {
            loops += source.loop && source.isPlaying ? 1 : 0;
        }

        return loops;
    }
}
