#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Core.Voxels;
using HaltNine.Booth;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>The desk gives way to every blow, and afterwards everything stands where the rules put it.</summary>
public sealed class PhysicalDeskTests
{
    private readonly Rehearsal _rehearsal = new Rehearsal();

    private DayScene Day => _rehearsal.Day;

    [SetUp]
    public void StartFromTheUsualSettings() => Options.KeepInMemory();

    [TearDown]
    public void GoBackToTheRealSettings()
    {
        Options.ReducedMotion = false;
        Options.NoFlash = false;
        Options.KeepInMemory(false);
    }

    [UnityTest]
    public IEnumerator TheLidWaitsForItsLatchesFallsAndBouncesOnce()
    {
        yield return AtTheDesk();
        var angles = new List<float>();
        int down = -1;
        int hits = 0;
        Day.Booth.Bag.LidDown += () =>
        {
            // The lid is on its way up again before anybody can measure it at its lowest.
            down = angles.Count;
            hits++;
        };
        Must(Day.Do(new OpenBag()));
        bool hadLatches = false;
        for (float waited = 0f; waited < 3f; waited += Time.deltaTime)
        {
            yield return null;
            angles.Add(Mathf.DeltaAngle(0f, GameObject.Find("Front").transform.localEulerAngles.x));
            hadLatches |= GameObject.Find("Latch") != null;
        }

        float bounce = angles.Skip(down).Max();
        Assert.That(hadLatches, "the latches flick");
        Assert.That(hits, Is.EqualTo(1));
        Assert.That(down, Is.GreaterThan(0));
        Assert.That(bounce, Is.InRange(-88f, -70f), "it bounces, and not far");
        Assert.That(angles[^1], Is.EqualTo(-90f).Within(0.05f));
        Assert.That(GameObject.Find("Latch"), Is.Null, "and nothing of them stays");
        Assert.That(Day.Booth.Bag.IsStill);
    }

    [UnityTest]
    public IEnumerator EveryBagHasLatchesThatCanFlick()
    {
        yield return _rehearsal.Open(21);
        byte steel = Day.Rules.Materials.ByKey("steel").Id;
        byte brass = Day.Rules.Materials.ByKey("brass").Id;
        foreach ((string bag, int latches) in new[] { ("suitcase_oxblood", 2), ("doctor_bag", 1), ("instrument_case", 3), ("hat_box", 1), ("tool_chest", 1) })
        {
            VoxelVolume volume = Day.Rules.Models.Single(m => m.Id == "model." + bag).Volume;
            Assert.That(Latch.FindOn(volume, steel, brass), Has.Count.EqualTo(latches), bag);
        }
    }

    [UnityTest]
    public IEnumerator AnOverloadThrowsEverythingAndItAllLandsWhereItStood()
    {
        yield return AtTheDesk();
        Transform bag = GameObject.Find("Bag").transform;
        Transform stamp = GameObject.Find("booth_stamp_pass").transform;
        Transform paper = Paper();
        float light = Key().intensity;
        var before = (bag.position, bag.rotation, stamp.position);
        float paperBefore = paper.position.y;
        float bagUp = 0f;
        float stampUp = 0f;
        float paperUp = 0f;
        float brightest = 0f;
        bool hadSparks = false;
        Day.Booth.Overload();
        for (float waited = 0f; waited < 4f; waited += Time.deltaTime)
        {
            yield return null;
            bagUp = Mathf.Max(bagUp, bag.position.y - before.Item1.y);
            stampUp = Mathf.Max(stampUp, stamp.position.y - before.Item3.y);
            paperUp = Mathf.Max(paperUp, paper.position.y - paperBefore);
            brightest = Mathf.Max(brightest, Key().intensity);
            hadSparks |= Sparks().enabled;
        }

        Debug.Log($"MEASURED overload: bag {bagUp * 1000f:0.0} mm, stamp {stampUp * 1000f:0.0} mm, paper {paperUp * 1000f:0.0} mm, lamp {brightest / light:0.00} times");
        Assert.That(bagUp, Is.GreaterThan(0.004f));
        Assert.That(stampUp, Is.GreaterThan(0.004f));
        Assert.That(paperUp, Is.GreaterThan(0.015f));
        Assert.That(brightest, Is.GreaterThan(light * 1.3f));
        Assert.That(hadSparks);
        Assert.That((bag.position, bag.rotation, stamp.position), Is.EqualTo(before));
        Assert.That(paper.position.y, Is.EqualTo(paperBefore));
        Assert.That(Key().intensity, Is.EqualTo(light));
        Assert.That(Sparks().enabled, Is.False);
    }

    [UnityTest]
    public IEnumerator ATrainOnlyMakesThingsTremble()
    {
        yield return AtTheDesk();
        List<LyingPaper> lying = Day.Booth.Papers.Save();
        Vector3 bag = GameObject.Find("Bag").transform.position;
        Transform paper = Paper();
        float before = paper.position.y;
        float highest = 0f;
        for (int i = 0; i < 60; i++)
        {
            if (i % 6 == 0)
            {
                Day.Booth.Shake(0.14f);
            }

            yield return null;
            highest = Mathf.Max(highest, paper.position.y - before);
            Assert.That(Day.Booth.IsAtRest, "a train going by does not keep anybody from saving");
        }

        Assert.That(highest, Is.InRange(0.0002f, 0.006f));
        Assert.That(Day.Booth.Papers.Save(), Is.EqualTo(lying));
        Assert.That(GameObject.Find("Bag").transform.position, Is.EqualTo(bag));
    }

    [UnityTest]
    public IEnumerator TheSettingsForMotionAndFlashesHold()
    {
        yield return AtTheDesk();
        float light = Key().intensity;
        Options.NoFlash = true;
        Day.Booth.Overload();
        float paperBefore = Paper().position.y;
        float paperUp = 0f;
        for (int i = 0; i < 40; i++)
        {
            yield return null;
            paperUp = Mathf.Max(paperUp, Paper().position.y - paperBefore);
            Assert.That(Key().intensity, Is.EqualTo(light), "no flare");
            Assert.That(Sparks().enabled, Is.False, "no sparks");
        }

        Assert.That(paperUp, Is.GreaterThan(0.005f), "the rest still jumps");
        Day.FinishMotion();
        Options.NoFlash = false;
        Options.ReducedMotion = true;
        paperBefore = Paper().position.y;
        Vector3 bag = GameObject.Find("Bag").transform.position;
        Day.Booth.Overload();
        for (int i = 0; i < 40; i++)
        {
            yield return null;
            Assert.That(Paper().position.y, Is.EqualTo(paperBefore));
            Assert.That(GameObject.Find("Bag").transform.position, Is.EqualTo(bag));
            Assert.That(Sparks().enabled, Is.False, "nothing flies");
        }
    }

    /// <summary>A film of everything that moves on the desk, when frames are asked for.</summary>
    [UnityTest]
    public IEnumerator FilmThePhysicalDesk()
    {
        if (Rehearsal.FrameFolder == null)
        {
            yield break;
        }

        const int Second = 30;
        yield return _rehearsal.Open(21);
        Day.FinishMotion();
        _rehearsal.StartFilm("physical", 1.5f, isSmooth: true);
        Must(Day.Do(new OpenPlatform()));
        yield return _rehearsal.Film(Second * 8);
        Must(Day.Do(new CallNextPassenger()));
        yield return _rehearsal.Film(Second * 5 / 2);
        Must(Day.Do(new OpenBag()));
        yield return _rehearsal.Film(Second * 2);
        Must(Day.Do(new Weigh()));
        yield return _rehearsal.Film(Second * 5 / 2);
        Day.Booth.Overload();
        yield return _rehearsal.Film(Second * 2);
        Day.Change(view => view.Stamp = Verdict.Refuse);
        yield return _rehearsal.Film(Second / 3);
        Must(Day.Do(new Stamp(Verdict.Refuse)));
        yield return _rehearsal.Film(Second * 3 / 2);
        while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
        {
            Must(Day.Do(new CallNextPassenger()));
            Must(Day.Do(new Stamp(Verdict.Refuse)));
        }

        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        Day.FinishMotion();
        Must(Day.Do(new SendTrain()));
        yield return _rehearsal.Film(Second * 3);
        Day.Booth.Overload();
        yield return _rehearsal.Film(Second * 2);
        _rehearsal.EndFilm();
    }

    private static Light Key() => GameObject.Find("Lamp").GetComponent<Light>();

    private static MeshRenderer Sparks() => GameObject.Find("Sparks").GetComponent<MeshRenderer>();

    private static Transform Paper() => GameObject.Find("Papers").transform.GetChild(0);

    private IEnumerator AtTheDesk()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Day.FinishMotion();
        yield return null;
        yield return null;
    }

    private static void Must(Halt.Core.CommandResult result) => Assert.That(result.Accepted, Is.True, result.Rejection.ToString());
}
