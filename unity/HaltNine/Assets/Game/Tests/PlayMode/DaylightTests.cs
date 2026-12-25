#nullable enable
using System.Collections;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using HaltNine.Booth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>The light in the booth follows the phase of the day, and nothing else.</summary>
public sealed class DaylightTests
{
    private readonly Rehearsal _rehearsal = new Rehearsal();

    private DayScene Day => _rehearsal.Day;

    private Daylight Light => Day.Booth.Daylight!;

    [SetUp]
    public void StartFromTheUsualSettings() => Options.KeepInMemory();

    [TearDown]
    public void GoBackToTheRealSettings() => Options.KeepInMemory(false);

    [UnityTest]
    public IEnumerator TheLightFollowsTheDayAndStandsStillForACase()
    {
        yield return _rehearsal.Open(21);
        Assert.That((Light.Now, Light.IsStill), Is.EqualTo((TimeOfDay.Dawn, true)));
        float dawn = Platform();
        Must(Day.Do(new OpenPlatform()));
        yield return Wait(1f);
        Assert.That((Light.Now, Light.IsStill), Is.EqualTo((TimeOfDay.Day, false)), "the sun takes its time");

        // Somebody steps up, and by the time their bag lies there the light has settled.
        Must(Day.Do(new CallNextPassenger()));
        yield return Wait(1f);
        Assert.That(Light.IsStill);
        float day = Platform();
        Assert.That(day, Is.LessThan(dawn));
        Must(Day.Do(new Weigh()));
        Must(Day.Do(new Stamp(Verdict.Refuse)));
        yield return Wait(1f);
        Assert.That(Light.IsStill, "neither a tool nor a verdict changes it");
        Assert.That(Platform(), Is.EqualTo(day));

        // After a kill the light is there at once.
        yield return _rehearsal.Reopen();
        Assert.That((Light.Now, Light.IsStill), Is.EqualTo((TimeOfDay.Day, true)));
        Assert.That(Platform(), Is.EqualTo(day));
    }

    [Test]
    public void EveryPhaseHasItsTime()
    {
        Assert.That(Daylight.TimeOf(Phase.Dawn), Is.EqualTo(TimeOfDay.Dawn));
        Assert.That(Daylight.TimeOf(Phase.Train), Is.EqualTo(TimeOfDay.Day));
        Assert.That(Daylight.TimeOf(Phase.Board), Is.EqualTo(TimeOfDay.Day));
        Assert.That(Daylight.TimeOf(Phase.Dusk), Is.EqualTo(TimeOfDay.Evening));
        Assert.That(Daylight.TimeOf(Phase.DayOver), Is.EqualTo(TimeOfDay.Evening));
    }

    /// <summary>A film of the light, when frames are asked for: the real passage at dawn, and then into the evening.</summary>
    [UnityTest]
    public IEnumerator FilmTheLightOfTheDay()
    {
        if (Rehearsal.FrameFolder == null)
        {
            yield break;
        }

        const int Second = 30;
        yield return _rehearsal.Open(21);
        _rehearsal.StartFilm("light", 1.5f, isSmooth: true);
        yield return _rehearsal.Film(Second);
        Must(Day.Do(new OpenPlatform()));
        yield return _rehearsal.Film(Second * 7);

        // The end of the day shows the Board, so the evening is shown here at the window.
        Light.Show(Phase.Dusk, isCaseOpen: false, atOnce: false);
        yield return _rehearsal.Film(Second * 7);
        _rehearsal.EndFilm();
    }

    private static float Platform() => GameObject.Find("Night Light").GetComponent<Light>().intensity;

    private static IEnumerator Wait(float seconds)
    {
        for (float waited = 0f; waited < seconds; waited += Time.deltaTime)
        {
            yield return null;
        }
    }

    private static void Must(Halt.Core.CommandResult result) => Assert.That(result.Accepted, Is.True, result.Rejection.ToString());
}
