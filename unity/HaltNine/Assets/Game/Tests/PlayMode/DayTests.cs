#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Rules;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Saves;
using Halt.Core.Voxels;
using HaltNine.Booth;
using HaltNine.Stage;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

/// <summary>Plays the real scene through its own commands. Any console error fails a test.</summary>
public sealed class DayTests
{
    private readonly Rehearsal _rehearsal = new Rehearsal();

    private DayScene Day => _rehearsal.Day;

    [SetUp]
    public void StartFromTheUsualSettings() => Options.KeepInMemory();

    [TearDown]
    public void GoBackToTheRealSettings() => Options.KeepInMemory(false);

    [UnityTest]
    public IEnumerator OnePassengerFromArrivalToStamp()
    {
        yield return _rehearsal.Open(21);
        yield return _rehearsal.Frames("01-dawn", ScreenLayout.Cover, ScreenLayout.Inner, ScreenLayout.Mac);
        yield return _rehearsal.LayOut(ScreenLayout.Cover);
        for (int i = 0; i < 4; i++)
        {
            // Wrapped lines find their height a few frames after the panel.
            yield return null;
        }

        ScrollView dawn = Day.GetComponent<UIDocument>().rootVisualElement.Q<ScrollView>(className: "page");
        Assert.That(
            dawn.Query(className: "seal-offer").ToList().Count(offer => offer.worldBound.yMax <= dawn.worldBound.yMax + 1f),
            Is.EqualTo(Day.Now.Board.Offer.Count),
            "every seal on offer shows on a closed phone without scrolling");
        _rehearsal.EndFilm();
        Assert.That(
            Day.GetComponent<UIDocument>().rootVisualElement.Query<Label>(className: "seal-plan").ToList().Select(plan => plan.text),
            Is.EqualTo(Day.Now.Board.Offer.Select(seal => Day.Words.Game.Today(seal)).Where(plan => plan.Length > 0)));
        Must(Day.Do(new TakeSeal(0)));
        Must(Day.Do(new OpenPlatform()));
        yield return _rehearsal.Frames("02-train", ScreenLayout.Cover);
        Must(Day.Do(new CallNextPassenger()));
        yield return _rehearsal.Frames("03-passenger");
        Must(Day.Do(new Weigh()));
        Must(Day.Do(new OpenBag()));
        yield return _rehearsal.Frames("04-open");
        Must(Day.Do(new TakeXRay()));
        yield return _rehearsal.Frames("05-plate");
        Day.FinishMotion();
        yield return null;
        Assert.That(VolumeManager.instance.stack.GetComponent<Bloom>().intensity.value, Is.EqualTo(0f), "no halo lies over an empty space on the plate");
        PassengerView person = Day.Now.Desk.Passenger!;
        Fact first = person.Documents[0].Facts[0];
        Fact second = person.Documents[1].Facts[0];
        Day.Change(view =>
        {
            view.Page = "paper0";
            view.Toggle(first.Ref);
            view.Toggle(second.Ref);
        });
        yield return _rehearsal.Frames("06-thread", ScreenLayout.Cover);
        Must(Day.Do(new Cite(first.Ref, second.Ref)));
        Day.Change(view => view.Stamp = Verdict.Refuse);
        yield return _rehearsal.Frames("07-stamp", ScreenLayout.Cover, ScreenLayout.Mac);
        Must(Day.Do(new Stamp(Verdict.Refuse)));
        Assert.That(Day.Now.Desk.Results.Count, Is.EqualTo(1));
        Assert.That(Day.View.ResultsSeen, Is.EqualTo(0), "the result waits until the player has seen it");
        yield return _rehearsal.Frames("08-result", ScreenLayout.Cover, ScreenLayout.Inner);
    }

    [UnityTest]
    public IEnumerator TheBoardAndTheEvening()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
        {
            Must(Day.Do(new CallNextPassenger()));
            Must(Day.Do(new Stamp(Verdict.Pass)));
        }

        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        Must(Day.Do(new SendTrain()));
        Assert.That(Day.Now.Phase, Is.EqualTo(Phase.Board));
        yield return _rehearsal.Frames("09-board");
        if (Day.Now.Flaps.Evidence.Count > 0)
        {
            Day.Change(view => view.Evidence = 0);
            BoardPhase.TapCell(Day, 7);
            Assert.That(Day.Now.Board.Cells[7].IsPinned);
        }

        while (Day.Now.Board.Stage != BoardStage.Closed)
        {
            Must(Day.Do(new PullLever()));
            BoardPhase.TapCell(Day, 0);
            yield return _rehearsal.Frames("10-flips" + Day.Now.Board.Results.Count, ScreenLayout.Cover, ScreenLayout.Mac);
            Must(Day.Do(new ScoreBoard()));
        }

        yield return _rehearsal.Frames("11-closed", ScreenLayout.Cover);
        Must(Day.Do(new LeaveBoard()));
        yield return _rehearsal.Frames("12-evening");
        Must(Day.Do(new EndDay()));
        Assert.That(Day.Now.Day, Is.EqualTo(2));
    }

    [UnityTest]
    public IEnumerator AKillAnywhereComesBackToTheSameSpot()
    {
        yield return _rehearsal.Open(34);
        yield return KillAndCompare();
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        yield return KillAndCompare();
        Must(Day.Do(new OpenBag()));
        yield return KillAndCompare();
        Must(Day.Do(new TakeXRay()));
        Day.Change(view => view.Slice = 300);
        yield return KillAndCompare();
        Day.Change(view =>
        {
            view.Page = "paper1";
            view.Toggle(Day.Now.Desk.Passenger!.Documents[1].Facts[0].Ref);
        });
        yield return KillAndCompare();
        Day.Change(view => view.Stamp = Verdict.Detain);
        yield return KillAndCompare();
        Must(Day.Do(new Stamp(Verdict.Detain)));
        yield return KillAndCompare();
        Day.Change(view => view.ResultsSeen++);
        Must(Day.Do(new SendTrain()));
        yield return KillAndCompare();
        Must(Day.Do(new PullLever()));
        yield return KillAndCompare();
    }

    [UnityTest]
    public IEnumerator ATapOnTheBagMeansThePlaceUnderTheFinger()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Day.FinishMotion();
        VoxelProp bag = Prop("Bag");
        VoxelVolume closed = bag.Volume;
        for (var side = FaceDirection.Right; side <= FaceDirection.Toward; side++)
        {
            var view = new SurfaceView(closed, side);
            int u = view.SizeU / 2;
            int v = view.SizeV / 2;
            Vector3 inward = -Outward(side);
            int axis = (int)side / 2;
            Vector3 at = axis == 0 ? new Vector3(closed.SizeX / 2f, v + 0.5f, u + 0.5f)
                : axis == 1 ? new Vector3(u + 0.5f, closed.SizeY / 2f, v + 0.5f)
                : new Vector3(u + 0.5f, v + 0.5f, closed.SizeZ / 2f);
            var ray = new Ray(bag.ToScene(at) - inward, inward);
            Assert.That(Day.Booth.Bag.TryTap(ray, out Cut cut, out _, out _), Is.True, side.ToString());
            Assert.That((cut.Face, cut.U, cut.V), Is.EqualTo((side, u, v)));
        }

        // The front lies on the desk now, with its outer side down. A tap on it is still a cut into the front.
        Must(Day.Do(new OpenBag()));
        Day.FinishMotion();
        VoxelProp front = Prop("Front");
        VoxelBox box = Day.Now.Desk.Passenger!.Bag.Front[0];
        var middle = new Vector3(front.Volume.SizeX / 2 + 0.5f, front.Volume.SizeY / 2 + 0.5f, front.Volume.SizeZ);
        Assert.That(Day.Booth.Bag.TryTap(new Ray(front.ToScene(middle) + Vector3.up, Vector3.down), out Cut onFront, out _, out _), Is.True);
        Assert.That(
            (onFront.Face, onFront.U, onFront.V),
            Is.EqualTo((FaceDirection.Toward, box.LowX + (front.Volume.SizeX / 2), box.LowY + (front.Volume.SizeY / 2))));
        Must(Day.Do(onFront));
        yield return _rehearsal.Frames("13-cut", ScreenLayout.Cover, ScreenLayout.Mac);
    }

    [UnityTest]
    public IEnumerator SkippingEndsWhereWaitingEnds()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Must(Day.Do(new OpenBag()));
        Must(Day.Do(new Weigh()));
        for (float waited = 0f; waited < 7f; waited += Time.deltaTime)
        {
            yield return null;
        }

        Pose[] afterWaiting = Poses();
        yield return _rehearsal.Reopen();
        Day.FinishMotion();
        Pose[] afterSkipping = Poses();
        for (int i = 0; i < afterWaiting.Length; i++)
        {
            Assert.That(Vector3.Distance(afterWaiting[i].position, afterSkipping[i].position), Is.LessThan(0.0002f));
            Assert.That(Quaternion.Angle(afterWaiting[i].rotation, afterSkipping[i].rotation), Is.LessThan(0.1f));
        }
    }

    [UnityTest]
    public IEnumerator PiecesAndPapersComeBackWhereTheyLay()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Must(Day.Do(new Cut(FaceDirection.Toward, 20, 20)));
        Must(Day.Do(new Cut(FaceDirection.Right, 12, 20)));
        for (float waited = 0f; waited < 8f && !Day.Booth.IsAtRest; waited += Time.deltaTime)
        {
            yield return null;
        }

        yield return null;
        yield return null;
        Assert.That(Day.Booth.IsAtRest);
        int steps = Day.GetComponent<StepLoop>().StepsTaken;
        List<LyingPaper> papers = Day.Booth.Papers.Save();
        Vector3[] pieces = Day.Booth.Pieces.InUse.Select(p => p.transform.position).ToArray();
        Assert.That(pieces, Is.Not.Empty);
        for (int i = 0; i < 20; i++)
        {
            yield return null;
        }

        Assert.That(Day.GetComponent<StepLoop>().StepsTaken, Is.EqualTo(steps), "a still desk costs no physics");
        yield return _rehearsal.Frames("14-pieces", ScreenLayout.Cover, ScreenLayout.Mac);
        yield return _rehearsal.Reopen();
        Assert.That(Day.Booth.Papers.Save(), Is.EqualTo(papers));
        Vector3[] again = Day.Booth.Pieces.InUse.Select(p => p.transform.position).ToArray();
        Assert.That(again.Length, Is.EqualTo(pieces.Length));
        for (int i = 0; i < pieces.Length; i++)
        {
            Assert.That(Vector3.Distance(again[i], pieces[i]), Is.LessThan(0.0015f));
        }
    }

    [UnityTest]
    public IEnumerator TheLampShinesIntoTheOpenBagAndNotOnTheWall()
    {
        yield return OpenWithTheSuitcase();
        Must(Day.Do(new OpenBag()));
        yield return _rehearsal.Frames("30-lamp-bag");
        Day.Change(view => view.Page = "paper0");
        yield return _rehearsal.Frames("31-lamp-desk");
        Day.FinishMotion();
        yield return null;
        var measured = new Dictionary<string, float>();
        yield return _rehearsal.Measure(measured, ("bag", new Vector3(0.3f, 0.12f, 0.03f)), ("wall by the lamp", new Vector3(0.62f, 0.42f, 0.33f)));
        Debug.Log("MEASURED light: " + string.Join(", ", measured.Select(m => m.Key + " " + m.Value.ToString("0.000"))));
        Assert.That(measured["bag"], Is.GreaterThan(measured["wall by the lamp"] * 4f));
    }

    [UnityTest]
    public IEnumerator TheOpenBagGlowsAndNeverGlares()
    {
        try
        {
            foreach (bool isPhone in new[] { false, true })
            {
                Focus.LooksLikeAPhone = isPhone;
                yield return OpenWithTheSuitcase();
                Must(Day.Do(new OpenBag()));
                yield return _rehearsal.Frames(isPhone ? "44-glow-phone" : "44-glow-mac", ScreenLayout.Cover);
                if (isPhone)
                {
                    Must(Day.Do(new TakeXRay()));
                    yield return _rehearsal.Frames("45-plate-phone", ScreenLayout.Cover);
                    Day.Change(view => view.Page = Pages.Bag);
                }

                Day.FinishMotion();
                yield return null;

                // The mat beside the bag. With a glare it had 0.47, and the green was gone.
                var measured = new Dictionary<string, float>();
                yield return _rehearsal.Measure(measured, ("mat", new Vector3(0.06f, 0.002f, -0.2f)), ("lining", new Vector3(0.3f, 0.02f, -0.1f)));
                Debug.Log($"MEASURED glow, phone {isPhone}: mat {measured["mat"]:0.000}, lining {measured["lining"]:0.000}");
                Assert.That(measured["mat"], Is.LessThan(0.3f));
                Assert.That(measured["lining"], Is.LessThan(0.9f), "the cloth in the lid is not washed out");
            }
        }
        finally
        {
            Focus.LooksLikeAPhone = false;
        }
    }

    private IEnumerator OpenWithTheSuitcase()
    {
        // The bag of the approved picture.
        const string Suitcase = "suitcase_oxblood";
        for (ulong seed = 40; seed < 60; seed++)
        {
            yield return _rehearsal.Open(seed);
            Must(Day.Do(new OpenPlatform()));
            Must(Day.Do(new CallNextPassenger()));
            if (Day.Now.Desk.Passenger!.Bag.ModelId.EndsWith(Suitcase))
            {
                break;
            }
        }

        Assert.That(Day.Now.Desk.Passenger!.Bag.ModelId, Does.EndWith(Suitcase));
    }

    [UnityTest]
    public IEnumerator BeforeTheScaleEveryBagOfAModelFallsTheSame()
    {
        var weights = new Dictionary<string, (float Mass, Vector3 Centre)>();
        int compared = 0;
        for (ulong seed = 40; seed < 44; seed++)
        {
            yield return _rehearsal.Open(seed);
            Must(Day.Do(new OpenPlatform()));
            while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
            {
                Must(Day.Do(new CallNextPassenger()));
                Day.FinishMotion();
                var body = GameObject.Find("Bag").GetComponent<Rigidbody>();
                string model = Day.Now.Desk.Passenger!.Bag.ModelId;
                if (weights.TryGetValue(model, out var known))
                {
                    compared++;
                    Assert.That((body.mass, body.centerOfMass), Is.EqualTo(known), model);
                }

                weights[model] = (body.mass, body.centerOfMass);
                Assert.That(Day.Booth.Bag.Kilograms, Is.EqualTo(9f), "nobody knows the weight yet");
                Must(Day.Do(new Stamp(Verdict.Pass)));
                Day.FinishMotion();
                yield return null;
            }
        }

        Assert.That(compared, Is.GreaterThan(5));
    }

    [UnityTest]
    public IEnumerator ARunFromANewerGameIsLeftAlone()
    {
        yield return _rehearsal.Open(21);
        byte[] save = _rehearsal.Storage.Read("run.hsav")!;
        byte[] newer = _rehearsal.Storage.MakeNewer("run.hsav");
        Assert.That(newer, Is.Not.EqualTo(save));
        yield return _rehearsal.Reopen();
        Assert.That(Day.enabled, Is.False);
        Day.SendMessage("OnApplicationPause", true);
        Day.SendMessage("OnApplicationFocus", false);
        yield return null;
        Assert.That(_rehearsal.Storage.Read("run.hsav"), Is.EqualTo(newer));
    }

    [UnityTest]
    public IEnumerator ARunNobodyCanReadIsPutAside()
    {
        yield return _rehearsal.Open(21);
        byte[] broken = { 1, 2, 3, 4 };
        foreach (string name in new[] { "run", "run.backup1", "run.backup2", "run.backup3" })
        {
            _rehearsal.Storage.Write(name + ".hsav", broken);
        }

        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("No save could be read"));
        yield return _rehearsal.Reopen();
        Assert.That(Day.Run.LostOldRun);
        Assert.That(_rehearsal.Storage.Read("run.aside1.hsav"), Is.EqualTo(broken));
        Assert.That(_rehearsal.Storage.Read("run.aside1.backup3.hsav"), Is.EqualTo(broken));
        Assert.That(Day.Now.Day, Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator AQuickDoubleTapDoesNotStamp()
    {
        yield return AtTheDesk();
        DeskPhase.Press(Day, Verdict.Pass);
        DeskPhase.Press(Day, Verdict.Pass);
        Assert.That(Day.Now.Desk.Passenger, Is.Not.Null);
        Assert.That(Day.View.Stamp, Is.EqualTo(Verdict.Pass), "it stays in the hand");
        yield return new WaitForSecondsRealtime(0.4f);
        DeskPhase.Press(Day, Verdict.Pass);
        Assert.That(Day.Now.Desk.Passenger, Is.Null);
    }

    [UnityTest]
    public IEnumerator AStampNobodyNeedsSaysWhy()
    {
        yield return AtTheDesk();
        foreach (StampView stamp in Day.Now.Desk.Stamps)
        {
            Day.Change(view => view.LetGo());
            DeskPhase.Press(Day, stamp.Verdict);
            Assert.That(Day.View.Stamp, Is.EqualTo(stamp.IsInUse ? stamp.Verdict : (Verdict?)null), stamp.Verdict.ToString());
            if (!stamp.IsInUse)
            {
                Label said = Day.GetComponent<UIDocument>().rootVisualElement.Q<Label>(className: "toast");
                Assert.That(said.text, Is.EqualTo(Day.Words.Game.WhyNotInUse(stamp.Verdict)));
            }
        }

        yield return _rehearsal.Frames("33-locked", ScreenLayout.Cover, ScreenLayout.Inner);
    }

    [UnityTest]
    public IEnumerator TheFirstRunExplainsItself([Values(100, 200)] int textSize)
    {
        Options.TextSize = textSize;
        var seen = new List<HintKind>();
        var problems = new SortedSet<string>();
        yield return _rehearsal.Open(21, isFirstRun: true);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        yield return Look();
        while (Day.Now.Phase == Phase.Train)
        {
            if (Day.Now.Desk.Passenger != null)
            {
                Must(Day.Do(new Stamp(Verdict.Pass)));
            }

            Must(Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain ? Day.Do(new CallNextPassenger()) : Day.Do(new SendTrain()));
        }

        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        yield return Look();
        if (Day.Now.Flaps.Evidence.Count > 0)
        {
            Day.Change(view => view.Evidence = 0);
            BoardPhase.TapCell(Day, 7);
            yield return Look();
        }

        Must(Day.Do(new PullLever()));
        yield return Look();
        BoardPhase.TapCell(Day, 0);
        yield return Look();
        while (Day.Now.Board.ReflipsLeft > 0)
        {
            Must(Day.Do(new Reflip()));
        }

        yield return Look();
        Must(Day.Do(new ScoreBoard()));
        yield return Look();
        _rehearsal.EndFilm();
        Assert.That(seen, Is.SupersetOf(new[] { HintKind.Pressure, HintKind.Pull, HintKind.Lock, HintKind.Reflip, HintKind.Score }));
        Assert.That(problems, Is.Empty, string.Join("\n", problems));

        IEnumerator Look()
        {
            Day.FinishMotion();
            Hint? hint = Day.Words.Game.HintFor(Day.Now);
            if (hint != null)
            {
                seen.Add(hint.Kind);
            }

            foreach (ScreenLayout layout in (ScreenLayout[])System.Enum.GetValues(typeof(ScreenLayout)))
            {
                yield return _rehearsal.LayOut(layout);
                VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
                Assert.That(root.Query(className: "hint-card").ToList().Count, Is.EqualTo(hint == null ? 0 : 1));
                problems.UnionWith(LayoutAudit.Of(root).Select(problem => layout + ", " + (hint?.Kind.ToString() ?? "no hint") + ": " + problem));
            }

            Day.Pretend(null);
            _rehearsal.EndFilm();
            yield return _rehearsal.Frames("34-hint-" + textSize + "-" + (hint?.Kind.ToString() ?? "none"), ScreenLayout.Cover);
        }
    }

    [UnityTest]
    public IEnumerator OnlyTheFirstRunEverTeaches()
    {
        yield return _rehearsal.Open(21, isFirstRun: true);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        int papers = Day.Now.Desk.Passenger!.Documents.Count;
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Assert.That(papers, Is.LessThan(Day.Now.Desk.Passenger!.Documents.Count), "the first person ever brings few papers");

        yield return _rehearsal.Open(21, isFirstRun: true);
        ((IDesk)Day).StartAgain();
        Must(Day.Do(new OpenPlatform()));
        Assert.That(IsMarked(), Is.False, "starting over at once is still the first run");
        Must(Day.Do(new SendTrain()));
        Assert.That(IsMarked(), Is.True);

        bool IsMarked() => _rehearsal.Storage.Read("played-before") != null;
    }

    [UnityTest]
    public IEnumerator WhoeverGotOnAfterTheCountHasAMarkOfTheirOwn()
    {
        yield return _rehearsal.Open(21, isFirstRun: true);
        Must(Day.Do(new OpenPlatform()));
        Assert.That(Marks(), Has.Count.EqualTo(3), "on the first day ever everybody was counted");

        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
        {
            Must(Day.Do(new CallNextPassenger()));
            Assert.That(Marks(), Has.Count.EqualTo(4));
            Assert.That(Marks()[3].ClassListContains("tally-done"), Is.False, "the last one is still to come or at the desk");
            if (Day.Now.Desk.PassengersCalled == 1)
            {
                yield return _rehearsal.Frames("42-late", ScreenLayout.Cover, ScreenLayout.Inner);
            }

            Must(Day.Do(new Stamp(Verdict.Pass)));
        }

        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        Assert.That(Marks()[3].ClassListContains("tally-done"), "the last one has been seen");
        yield return _rehearsal.Frames("43-late-seen", ScreenLayout.Cover, ScreenLayout.Inner);

        List<VisualElement> Marks() => Day.GetComponent<UIDocument>().rootVisualElement.Query(className: "tally-row").ToList();
    }

    [UnityTest]
    public IEnumerator NoTabIsCutInTheMiddleOfAWord()
    {
        yield return OpenWithTheSuitcase();
        Must(Day.Do(new OpenBag()));
        foreach (ScreenLayout layout in new[] { ScreenLayout.Cover, ScreenLayout.Inner, ScreenLayout.HalfOpen, ScreenLayout.Mac })
        {
            foreach (string page in new[] { "paper0", "paper2", Pages.Bag })
            {
                Day.Change(view => view.Page = page);
                yield return _rehearsal.LayOut(layout);
                yield return null;
                yield return null;
                VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
                var sliding = root.Q<ScrollView>(className: "tabs-sliding");
                Rect seen = sliding.contentViewport.worldBound;
                bool goesOn = false;
                foreach (VisualElement part in sliding.contentContainer.Children().SelectMany(tab => tab.Children()))
                {
                    bool isCut = part.worldBound.xMin < seen.xMin - 1f || part.worldBound.xMax > seen.xMax + 1f;
                    goesOn |= isCut;
                    Assert.That(!isCut || part.resolvedStyle.opacity == 0f, $"{layout}, {page}: {(part as Label)?.text}");
                }

                bool hasArrow = root.Query(className: "tabs-more").ToList().Any(arrow => arrow.resolvedStyle.opacity > 0f);
                Assert.That(hasArrow, Is.EqualTo(goesOn), $"{layout}, {page}: an arrow where the row goes on");
                Assert.That(sliding.contentContainer.Children().Any(tab => tab.ClassListContains("tab-open") && tab.Children().All(part => part.resolvedStyle.opacity > 0f)), $"{layout}, {page}: the open tab shows its words");
            }
        }

        _rehearsal.EndFilm();
        Day.Change(view => view.Page = "paper2");
        yield return _rehearsal.Frames("46-tabs");
    }

    [UnityTest]
    public IEnumerator TheTrainAsksOnceWhilePeopleWait()
    {
        yield return AtTheDesk();
        Must(Day.Do(new Stamp(Verdict.Pass)));
        Day.FinishMotion();
        Assert.That(Day.Now.Desk.PassengersOnTrain, Is.GreaterThan(Day.Now.Desk.PassengersCalled));
        DeskPhase.SendOff(Day);
        DeskPhase.SendOff(Day);
        Assert.That(Day.Now.Phase, Is.EqualTo(Phase.Train), "a double tap only asks");
        yield return new WaitForSecondsRealtime(0.4f);
        Must(Day.Do(new CallNextPassenger()));
        Assert.That(Day.View.IsSendingTrain, Is.False, "calling somebody takes the question back");
        Must(Day.Do(new Stamp(Verdict.Pass)));
        Day.FinishMotion();
        DeskPhase.SendOff(Day);
        yield return new WaitForSecondsRealtime(0.4f);
        DeskPhase.SendOff(Day);
        Assert.That(Day.Now.Phase, Is.EqualTo(Phase.Board));
    }

    [UnityTest]
    public IEnumerator ATouchThatNeverEndsBlocksNothing()
    {
        yield return AtTheDesk();
        DeskPhase.PickUpPryBar(Day);
        Day.FinishMotion();
        yield return null;
        int Cuts() => Day.Now.Desk.Passenger!.Bag.Cuts.Count;
        Vector2 at = OnPanel(GameObject.Find("Bag").transform.position + (Vector3.up * 0.12f));

        // The app loses the screen with a finger on it, and the end of that touch never comes.
        Day.Touch.Down(5, at);
        Day.SendMessage("OnApplicationFocus", false);
        Day.SendMessage("OnApplicationFocus", true);
        TapBag();
        Assert.That(Cuts(), Is.EqualTo(1), "the first tap after coming back");
        Day.FinishMotion();
        yield return null;

        // Even when nobody says that the screen was gone, it works again after a moment.
        DeskPhase.PickUpPryBar(Day);
        Day.FinishMotion();
        yield return null;
        Day.Touch.Down(5, at);
        yield return new WaitForSecondsRealtime(1.7f);
        IDesk desk = Day;
        int before = Cuts();
        Vector2 paper = OnPanel(Day.Booth.transform.TransformPoint(Day.Booth.Papers.StampPlace()));
        desk.Change(view => view.LetGo());
        Day.FinishMotion();
        yield return null;
        Day.View.Page = Pages.Said;
        Day.Touch.Down(1, paper);
        Day.Touch.Up(1, paper);
        Assert.That(Day.View.Page, Is.Not.EqualTo(Pages.Said), "a tap on the papers opens one");
        Assert.That(Cuts(), Is.EqualTo(before));
    }

    [UnityTest]
    public IEnumerator AFingerMayHoldStill()
    {
        yield return AtTheDesk();
        yield return new WaitForSeconds(2f);
        LyingPaper Top() => Day.Booth.Papers.Save()[^1];
        Vector2 at = OnPanel(Day.Booth.transform.TransformPoint(Day.Booth.Papers.StampPlace()));
        LyingPaper before = Top();
        Day.Touch.Down(1, at);
        Day.Touch.Move(1, at);
        yield return new WaitForSecondsRealtime(3f);

        // A palm comes down beside it while the finger is still there.
        Day.Touch.FingersDown = () => 2;
        Day.Touch.Down(2, at + new Vector2(60f, 0f));
        Day.Touch.Up(2, at + new Vector2(60f, 0f));
        for (int i = 1; i <= 10; i++)
        {
            Day.Touch.Move(1, at + new Vector2(-4f * i, 0f));
            yield return null;
        }

        yield return new WaitForSecondsRealtime(3f);
        Day.Touch.Move(1, at + new Vector2(-60f, 0f));
        yield return new WaitForSecondsRealtime(0.4f);
        Assert.That(Top().Document, Is.EqualTo(before.Document));
        Assert.That(Top().X, Is.LessThan(before.X - 10), "the paper still follows");
        Day.Touch.Up(1, at + new Vector2(-60f, 0f));
    }

    [UnityTest]
    public IEnumerator OnlyACleanTapCuts()
    {
        yield return AtTheDesk();
        DeskPhase.PickUpPryBar(Day);
        int Cuts() => Day.Now.Desk.Passenger!.Bag.Cuts.Count;

        // The camera has just started to move.
        yield return null;
        TapBag();
        Assert.That(Cuts(), Is.Zero, "no cut while the camera moves");
        Day.FinishMotion();
        yield return null;

        Vector2 bag = OnPanel(GameObject.Find("Bag").transform.position + (Vector3.up * 0.12f));
        Day.Touch.Down(1, bag);
        Day.Touch.Down(2, bag);
        Day.Touch.Up(2, bag);
        Day.Touch.Up(1, bag);
        Assert.That(Cuts(), Is.Zero, "two fingers are no tap");

        Day.Touch.Down(1, bag);
        yield return new WaitForSecondsRealtime(0.7f);
        Day.Touch.Up(1, bag);
        Assert.That(Cuts(), Is.Zero, "a long hold is no tap");

        TapBag();
        Assert.That(Cuts(), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator AResultCardKeepsTapsFromTheBooth()
    {
        yield return AtTheDesk();
        Must(Day.Do(new Stamp(Verdict.Pass)));
        Day.FinishMotion();
        Assert.That(Day.Screen.IsCovered);
        Day.View.ResultsSeen = 0;
        Must(Day.Do(new CallNextPassenger()));
        Day.FinishMotion();
        yield return null;
        Assert.That(Day.Screen.IsCovered, "the card is still open");
        Day.View.IsPrying = true;
        TapBag();
        Assert.That(Day.Now.Desk.Passenger!.Bag.Cuts, Is.Empty);
    }

    [UnityTest]
    public IEnumerator TheNearestThingIsTouched()
    {
        yield return AtTheDesk();
        Vector3 bag = GameObject.Find("Bag").transform.position + (Vector3.up * 0.1f);
        Vector3 stamp = GameObject.Find("booth_stamp_seal").GetComponent<MeshRenderer>().bounds.center;
        var throughBoth = new Ray(stamp - ((bag - stamp).normalized * 0.4f), (bag - stamp).normalized);
        Assert.That(Day.Booth.WhatIsAt(throughBoth).Kind, Is.EqualTo(TouchedKind.Stamp));
        var past = new Ray(bag + (Vector3.back * 1f), Vector3.forward);
        Assert.That(Day.Booth.WhatIsAt(past).Kind, Is.EqualTo(TouchedKind.Bag));
        Must(Day.Do(new Weigh()));
        Day.FinishMotion();
        bag = GameObject.Find("Bag").transform.position + (Vector3.up * 0.1f);
        Assert.That(Day.Booth.WhatIsAt(new Ray(bag + Vector3.back, Vector3.forward)).Kind, Is.EqualTo(TouchedKind.Bag), "also on the scale");
    }

    [UnityTest]
    public IEnumerator TheEveningShowsWhatMattered()
    {
        yield return AtTheBoard();
        if (Day.Now.Flaps.Evidence.Count > 0)
        {
            Day.Change(view => view.Evidence = 0);
            BoardPhase.TapCell(Day, 7);
        }

        while (Day.Now.Board.Stage != BoardStage.Closed)
        {
            Must(Day.Do(new PullLever()));
            Must(Day.Do(new ScoreBoard()));
        }

        Must(Day.Do(new LeaveBoard()));
        Day.FinishMotion();
        yield return null;
        BestPullView best = Day.Now.DayEnd!.BestPull!;
        Mesh[] shown = Flaps();
        for (int cell = 0; cell < shown.Length; cell++)
        {
            CellFlap scored = best.Result.Cells[cell];
            Assert.That(shown[cell], Is.SameAs(Day.Booth.Board.MeshOf(scored.Flap, scored.IsPinned, cell == best.Carrier?.Cell)), "cell " + cell);
        }

        VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
        Assert.That(root.Query(className: "moment").ToList().Count, Is.EqualTo(Day.Words.Game.WhatMattered(Day.Now).Count));
        yield return _rehearsal.Frames("39-evening", ScreenLayout.Cover, ScreenLayout.Inner);
        Must(Day.Do(new EndDay()));
        Assert.That(Day.Now.DayEnd, Is.Null);
    }

    [UnityTest]
    public IEnumerator APageFoldsAwayOnAClosedPhone()
    {
        yield return AtTheDesk();
        yield return _rehearsal.LayOut(ScreenLayout.Cover);
        VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
        float StageHeight() => Day.Screen.Stage.worldBound.height;
        bool HasPage() => root.Q<ScrollView>(className: "page") != null;
        float before = StageHeight();
        Day.Screen.TapTab("paper0");
        yield return null;
        yield return null;
        Assert.That(HasPage(), Is.False, "a tap on the open page folds it");
        Assert.That(StageHeight(), Is.GreaterThan(before * 1.3f), "and the booth gets its room");
        yield return _rehearsal.Frames("41-folded", ScreenLayout.Cover);
        yield return _rehearsal.Reopen();
        Assert.That(Day.View.IsFolded, "a kill keeps it folded");
        yield return _rehearsal.LayOut(ScreenLayout.Cover);
        root = Day.GetComponent<UIDocument>().rootVisualElement;
        Day.Screen.TapTab("paper1");
        yield return null;
        Assert.That(HasPage(), "any tab brings a page back");
        Assert.That(Day.View.Page, Is.EqualTo("paper1"));

        DeskPhase.Press(Day, Verdict.Refuse);
        yield return null;
        Assert.That(HasPage(), Is.False, "nobody reads with a stamp in hand");
        Day.Screen.TapTab("paper1");
        yield return null;
        Assert.That(HasPage(), Is.True);
        Assert.That(Day.View.Stamp, Is.Null);
        yield return _rehearsal.LayOut(ScreenLayout.Inner);
        Day.Change(view => view.IsFolded = true);
        Assert.That(HasPage(), Is.True, "only the closed phone folds");
        _rehearsal.EndFilm();
    }

    [UnityTest]
    public IEnumerator PressurePaysForFlipsAndExhibitsOpenPins()
    {
        // Somebody whose bag holds something forbidden in plain sight.
        for (ulong seed = 1; seed < 200 && (Day == null || Day.Now.Board.ExhibitsLeft == 0); seed++)
        {
            GameSession run = GameSession.Start(seed, _rules ??= LoadedContent.Load().Rules);
            if (!EarnExhibit(command => run.Execute(command), run.Observe))
            {
                continue;
            }

            yield return _rehearsal.Open(seed);
            Assert.That(EarnExhibit(command => Day!.Do(command), () => Day!.Now));
        }

        Assert.That(Day!.Now.Board.ExhibitsLeft, Is.GreaterThan(0), "no seed had an Exhibit");
        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count - 1);
        Day.FinishMotion();
        yield return _rehearsal.Frames("35-exhibit-result", ScreenLayout.Cover);
        Assert.That(GameObject.Find("Exhibit Tag"), Is.Not.Null, "it hangs on the Board at once");
        Assert.That(Day.Booth.Find.IsShown, "the forbidden thing lies on the desk while its card is open");
        float foot = GameObject.Find("Find").GetComponentsInChildren<MeshRenderer>().Min(part => part.bounds.min.y);
        Assert.That(foot - Day.Booth.transform.TransformPoint(Places.Find).y, Is.EqualTo(0f).Within(0.004f), "it stands on the mat");
        Must(Day.Do(new SendTrain()));
        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        Day.FinishMotion();
        VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
        Assert.That(root.Query(className: "pin-place").ToList().Count, Is.EqualTo(Day.Now.Board.PinsAllowed));
        Assert.That(root.Query(className: "exhibit-tag").ToList().Count, Is.EqualTo(Day.Now.Board.PinsAllowed - Day.Rules.Board.PinsPerPull));
        yield return _rehearsal.Frames("36-exhibit-pins");

        Must(Day.Do(new PullLever()));
        Day.FinishMotion();
        yield return _rehearsal.Frames("37-paid-flip");
        int price = Day.Now.Board.ReflipPrice;
        while (Day.Now.Board.ReflipsLeft > 0)
        {
            int before = Day.Now.Board.Pressure;
            bool isFree = Day.Now.Board.FreeReflipsLeft > 0;
            Must(Day.Do(new Reflip()));
            Day.FinishMotion();
            Assert.That(Day.Now.Board.Pressure, Is.EqualTo(isFree ? before : before - price));
            Assert.That(root.Query(className: "steam-full").ToList().Count, Is.EqualTo(Mathf.Min(8, Day.Now.Board.Pressure / price)));
        }

        yield return _rehearsal.Frames("38-no-steam");
        while (Day.Now.Board.Stage != BoardStage.Closed)
        {
            Must(Day.Do(Day.Now.Board.Stage == BoardStage.Flipping ? (Command)new ScoreBoard() : new PullLever()));
        }

        Must(Day.Do(new LeaveBoard()));
        Day.FinishMotion();
        yield return null;
        Assert.That(root.Query(className: "moment").ToList().Count(moment => moment.Q(className: "exhibit-tag") != null), Is.EqualTo(1), "the evening says what the find was worth");
        yield return _rehearsal.Frames("40-exhibit-evening", ScreenLayout.Cover);
    }

    private static GameRules? _rules;

    private static bool EarnExhibit(System.Func<Command, CommandResult> act, System.Func<Observation> look)
    {
        act(new OpenPlatform());
        while (act(new CallNextPassenger()).Accepted)
        {
            act(new OpenBag());
            PassengerView person = look().Desk.Passenger!;
            Fact? found = person.Bag.Items.Select(item => item.Fact).FirstOrDefault();
            if (found != null)
            {
                act(new Cite(found.Ref));
            }

            act(new Stamp(Verdict.Detain));
            if (look().Board.ExhibitsLeft > 0)
            {
                return true;
            }
        }

        return false;
    }

    [UnityTest]
    public IEnumerator TheCountTellsHowTheDayEnds([Values(21ul, 22ul, 23ul, 24ul, 25ul, 26ul)] ulong seed)
    {
        yield return AtTheBoard(seed);
        var told = new List<string>();
        Day.Sounds.Due += id =>
        {
            if (id == "board.duty_met" || id == "board.duty_missed")
            {
                told.Add(id);
            }
        };
        while (Day.Now.Board.Stage != BoardStage.Closed)
        {
            Must(Day.Do(new PullLever()));
            Must(Day.Do(new ScoreBoard()));
            Assert.That(told, Is.Empty, "nothing gives the end away before the count gets there");
            for (float waited = 0f; waited < 12f && Day.IsShowing; waited += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(Day.IsShowing, Is.False);
            float made = Mathf.Clamp01((float)Day.Now.Board.Total.Value / Day.Now.Board.Duty);
            Assert.That(Day.Booth.Board.GaugeTarget, Is.EqualTo(made).Within(0.001f));
        }

        Assert.That(told, Is.EqualTo(new[] { Day.Now.Board.DutyMet ? "board.duty_met" : "board.duty_missed" }));
        Debug.Log("MEASURED day at the Board, seed " + seed + ": " + told[0]);
    }

    [UnityTest]
    public IEnumerator CrossingTheDutyIsAMomentOfItsOwn()
    {
        yield return AtTheBoard();
        PullScored? best = null;
        while (Day.Now.Board.Stage != BoardStage.Closed)
        {
            Must(Day.Do(new PullLever()));
            CommandResult scored = Day.Do(new ScoreBoard());
            Must(scored);
            PullScored pull = scored.Events.OfType<PullScored>().Single();
            best = best == null || pull.Result.Sheet.Total.Value > best.Result.Sheet.Total.Value ? pull : best;
        }

        // The same pull on a day whose Duty it reaches halfway through.
        Day.FinishMotion();
        var easy = new PullScored(best!.Pull, best.Result, best.Result.Sheet.Total, best.Result.Sheet.Total.Value * 2 / 3);
        var told = new List<string>();
        Day.Sounds.Due += id => told.Add(id);
        bool films = Rehearsal.FrameFolder != null;
        if (films)
        {
            _rehearsal.StartFilm("duty");
        }

        Day.Shows.Count(easy, new BoardClosed(true));
        Assert.That(told, Has.No.Member("board.duty_met"));
        bool toldWhileCounting = false;
        for (float waited = 0f; waited < 12f && Day.IsShowing; waited += Time.deltaTime)
        {
            if (films)
            {
                yield return _rehearsal.Film(1);
            }

            yield return null;
            toldWhileCounting |= Day.IsShowing && told.Contains("board.duty_met");
        }

        Assert.That(toldWhileCounting, "it is told where the line is crossed and not at the end");
        Assert.That(told.Count(id => id == "board.duty_met"), Is.EqualTo(1));
        if (films)
        {
            _rehearsal.EndFilm();
        }

        // Skipping the count still tells it, once.
        told.Clear();
        Day.Shows.Count(easy, new BoardClosed(true));
        Day.FinishMotion();
        Assert.That(told.Count(id => id == "board.duty_met"), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator TheWaveAndTheCountEndInTheTruePicture()
    {
        yield return AtTheBoard();
        Must(Day.Do(new PullLever()));
        Assert.That(Day.Booth.Board.IsWaving);
        IDesk desk = Day;
        desk.Do(new ScoreBoard());
        Assert.That(Day.Now.Board.Stage, Is.EqualTo(BoardStage.Flipping), "the first tap only ends the wave");
        Assert.That(Day.Booth.Board.IsWaving, Is.False);
        int[] skipped = Flaps().Select(m => m.vertexCount).ToArray();
        yield return _rehearsal.Reopen();
        Assert.That(Flaps().Select(m => m.vertexCount), Is.EqualTo(skipped));

        Must(Day.Do(new Reflip()));
        for (float waited = 0f; waited < 6f && Day.Booth.Board.IsWaving; waited += Time.deltaTime)
        {
            yield return null;
        }

        Assert.That(Day.Booth.Board.IsWaving, Is.False);
        int[] after = Flaps().Select(m => m.vertexCount).ToArray();
        yield return _rehearsal.Reopen();
        Assert.That(Flaps().Select(m => m.vertexCount), Is.EqualTo(after));
    }

    [Test]
    public void ACellHangsOnlyWhenItCouldFinishSomethingBig()
    {
        var suits = new Suit?[BoardGrid.Cells];
        suits[0] = suits[1] = suits[2] = Suit.Paper;
        Assert.That(BigChance.IsAt(3, suits), "a fourth in a row");
        Assert.That(BigChance.IsAt(4, suits), Is.False);
        suits[1] = Suit.Goods;
        Assert.That(BigChance.IsAt(3, suits), Is.False);
        suits[3] = Suit.Word;
        Assert.That(BigChance.IsAt(4, suits), Is.False, "Paper is there twice");
        suits[2] = Suit.Coin;
        Assert.That(BigChance.IsAt(4, suits), "the fifth suit of a row");
        suits = new Suit?[BoardGrid.Cells];
        suits[2] = suits[6] = suits[7] = suits[12] = Suit.Body;
        Assert.That(BigChance.IsAt(8, suits), "the last arm of a plus");
    }

    [UnityTest]
    public IEnumerator LessMotionKeepsEverySoundAndKnock()
    {
        bool before = Options.ReducedMotion;
        try
        {
            Options.ReducedMotion = false;
            var usual = new Heard();
            yield return HearADay(usual);
            Options.ReducedMotion = true;
            var calm = new Heard();
            yield return HearADay(calm);

            // The wave has sounds for flaps in the air. Without a wave there are none, but it is still heard landing.
            usual.Sounds.ExceptWith(new[] { "board.flap", "board.hesitate" });
            Assert.That(calm.Sounds, Is.SupersetOf(usual.Sounds));
            foreach (string sound in new[] { "bag.set_heavy", "scale.sink", "scale.settle", "stamp.refuse", "board.flap_land", "board.count" })
            {
                Assert.That(calm.Sounds, Does.Contain(sound));
            }

            Assert.That(calm.Knocks.Keys, Is.EquivalentTo(usual.Knocks.Keys));
        }
        finally
        {
            Options.ReducedMotion = before;
        }
    }

    [UnityTest]
    public IEnumerator LessMotionEasesAndNeverSwings()
    {
        bool before = Options.ReducedMotion;
        try
        {
            Options.ReducedMotion = true;
            yield return _rehearsal.Open(21);
            Must(Day.Do(new OpenPlatform()));
            Must(Day.Do(new CallNextPassenger()));
            Transform shade = GameObject.Find("shade").transform;
            Quaternion shadeAtRest = shade.localRotation;
            var heights = new List<float>();
            for (float waited = 0f; waited < 2.5f; waited += Time.deltaTime)
            {
                yield return null;
                if (GameObject.Find("Bag") is { } bag)
                {
                    heights.Add(bag.transform.localPosition.y);
                    Assert.That(Quaternion.Angle(bag.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f), "the bag does not rock");
                }
            }

            Assert.That(heights[0], Is.InRange(0.01f, 0.07f), "it starts just above the desk");
            Assert.That(heights.Zip(heights.Skip(1), (a, b) => b <= a + 0.00001f), Is.All.True, "and only sinks");
            Assert.That(heights.Distinct().Count(), Is.GreaterThan(5), "in more than one jump");
            Must(Day.Do(new Weigh()));
            Must(Day.Do(new OpenBag()));
            float highest = -360f;
            for (float waited = 0f; waited < 2f; waited += Time.deltaTime)
            {
                yield return null;
                float angle = Mathf.DeltaAngle(0f, GameObject.Find("Front").transform.localEulerAngles.x);
                highest = Mathf.Max(highest, angle);
                Assert.That(Quaternion.Angle(shade.localRotation, shadeAtRest), Is.LessThan(0.01f), "the lamp hangs still");
            }

            Assert.That(highest, Is.GreaterThan(-60f), "the front eases down");
        }
        finally
        {
            Options.ReducedMotion = before;
        }
    }

    [UnityTest]
    public IEnumerator FlatThingsTickQuietly()
    {
        yield return AtTheDesk();
        yield return _rehearsal.LayOut(ScreenLayout.Cover);
        var heard = new List<string>();
        Day.Sounds.Due += id => heard.Add(id);
        VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
        Click(root.Query(className: "tab").ToList()[1]);
        Click(root.Q(className: "field"));
        Assert.That(heard, Is.EqualTo(new[] { "paper.slide", Sounds.Tap }));
        heard.Clear();
        Click(root.Q(className: "stamp"));
        Assert.That(heard, Has.No.Member(Sounds.Tap), "a stamp has a sound of its own");
        _rehearsal.EndFilm();

        static void Click(VisualElement what)
        {
            using ClickEvent click = ClickEvent.GetPooled();
            click.target = what;
            what.SendEvent(click);
        }
    }

    [UnityTest]
    public IEnumerator ThePhotographShowsWhatThePaperSays()
    {
        yield return AtTheDesk();
        Portrait portraits = Day.Booth.Portraits;
        string body = Day.Now.Desk.Passenger!.BodyId;
        string[] hats = Day.Rules.World.People.Hats.Select(hat => hat.Id).ToArray();
        string[] scars = Day.Rules.World.People.Scars.Select(scar => scar.Id).ToArray();
        foreach ((int width, int height) in new[] { (18, 22), (Portrait.Width, Portrait.Height) })
        {
            var known = new Dictionary<string, string>();
            foreach (string hat in hats)
            {
                foreach (string scar in scars)
                {
                    string picture = System.Convert.ToBase64String(portraits.Draw(body, hat, scar, width, height));
                    Assert.That(known.ContainsKey(picture), Is.False, hat + " with " + scar + " looks like " + (known.TryGetValue(picture, out string other) ? other : ""));
                    known.Add(picture, hat + " with " + scar);
                }
            }
        }

        int same = 0;
        int different = 0;
        for (ulong seed = 60; seed < 90; seed++)
        {
            GameSession run = GameSession.Start(seed, Day.Rules);
            run.Execute(new OpenPlatform());
            while (run.Execute(new CallNextPassenger()).Accepted)
            {
                PassengerView person = run.Observe().Desk.Passenger!;
                (string Hat, string Scar) face = Portrait.FaceIn(person.Face)!.Value;
                Assert.That(face, Is.EqualTo((person.HatId, person.ScarId)), "the person at the window is drawn from the same");
                foreach (DocumentView paper in person.Documents)
                {
                    if (Portrait.FaceIn(paper.Facts) is not { } photo)
                    {
                        continue;
                    }

                    bool isSame = portraits.Draw(person.BodyId, photo.Hat, photo.Scar).SequenceEqual(portraits.Draw(person.BodyId, face.Hat, face.Scar));
                    Assert.That(isSame, Is.EqualTo(photo == face));
                    same += isSame ? 1 : 0;
                    different += isSame ? 0 : 1;
                }

                run.Execute(new Stamp(Verdict.Pass));
            }
        }

        Debug.Log($"MEASURED photographs: {same} like the face, {different} not");
        Assert.That(same, Is.GreaterThan(0));
        Assert.That(different, Is.GreaterThan(0));
    }

    [UnityTest]
    public IEnumerator EverySealHasAPictureOfItsOwn()
    {
        yield return AtTheDesk();
        var known = new HashSet<string>();
        foreach (var region in Day.Rules.World.Regions)
        {
            Texture2D sign = Signs.OfSeal(region.SealShape.Id);
            string dots = "";
            for (int i = 0; i < 256; i++)
            {
                bool isInk = Signs.HasDot(sign, i % 16, i / 16);
                dots += isInk ? "#" : ".";
                Assert.That(isInk && (i % 16 is 0 or 15 || i / 16 is 0 or 15), Is.False, region.SealShape.Id + " needs its rim free, or a paper cuts it off");
            }

            Assert.That(dots, Does.Contain("#"));
            Assert.That(known.Add(dots), region.SealShape.Id + " looks like another one");
        }

        // The chapters of the rulebook that name the seals, for a look with one's own eyes.
        for (int region = 0; region < Day.Rules.World.Regions.Count; region++)
        {
            const int BeforeRegions = 2;
            Day.View.Chapters.Clear();
            Day.View.Chapters.Add(BeforeRegions + region);
            Day.Change(view => view.Page = Pages.Rules);
            yield return _rehearsal.Frames("32-seal" + region, ScreenLayout.Cover);
        }
    }

    [UnityTest]
    public IEnumerator TheThreadIsPulledOnlyOnce()
    {
        yield return AtTheDesk();
        PassengerView person = Day.Now.Desk.Passenger!;
        Day.Change(view => view.Toggle(person.Documents[0].Facts[0].Ref));
        Day.Change(view => view.Toggle(person.Documents[1].Facts[0].Ref));
        Assert.That(Thread().IsStill, Is.False, "just tied, so it sways");
        Must(Day.Do(new Weigh()));
        Assert.That(Thread().IsStill, "weighing does not tie it again");
        Day.Pretend(Rehearsal.ShapeOf(ScreenLayout.Inner));
        Assert.That(Thread().IsStill, "neither does unfolding");
        Day.Pretend(null);

        HangingThread Thread() => Day.GetComponent<UIDocument>().rootVisualElement.Q<HangingThread>();
    }

    /// <summary>One passenger and one pull, with everything that was due to be heard and felt.</summary>
    private IEnumerator HearADay(Heard heard)
    {
        yield return _rehearsal.Open(21);
        Day.Sounds.Due += id => heard.Sounds.Add(id);
        void Knock(Pulse pulse) => heard.Knocks[pulse] = heard.Knocks.TryGetValue(pulse, out int times) ? times + 1 : 1;
        Haptics.Due += Knock;
        try
        {
            Must(Day.Do(new OpenPlatform()));
            Must(Day.Do(new CallNextPassenger()));
            yield return Wait(2f);
            Must(Day.Do(new Weigh()));
            yield return Wait(2f);
            Must(Day.Do(new OpenBag()));
            yield return Wait(1.2f);
            Must(Day.Do(new Cut(FaceDirection.Right, 12, 20)));
            yield return Wait(1.2f);
            Must(Day.Do(new Stamp(Verdict.Refuse)));
            yield return Wait(1.2f);
            Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
            Must(Day.Do(new SendTrain()));
            Must(Day.Do(new PullLever()));
            yield return Wait(3.5f);
            Must(Day.Do(new ScoreBoard()));
            yield return Wait(4f);
        }
        finally
        {
            Haptics.Due -= Knock;
        }

        IEnumerator Wait(float seconds)
        {
            for (float waited = 0f; waited < seconds; waited += Time.deltaTime)
            {
                yield return null;
            }
        }
    }

    private sealed class Heard
    {
        public HashSet<string> Sounds { get; } = new HashSet<string>();

        public Dictionary<Pulse, int> Knocks { get; } = new Dictionary<Pulse, int>();
    }

    [UnityTest]
    public IEnumerator BigTextStillFits()
    {
        int before = Options.TextSize;
        try
        {
            Options.TextSize = 200;
            yield return AtTheDesk();
            yield return _rehearsal.Frames("20-big-passport", ScreenLayout.Cover, ScreenLayout.Inner);
            foreach (ScreenLayout layout in new[] { ScreenLayout.Cover, ScreenLayout.Inner })
            {
                yield return _rehearsal.LayOut(layout);
                VisualElement root = Day.GetComponent<UIDocument>().rootVisualElement;
                Rect page = root.Q<ScrollView>("paper0").worldBound;
                int whole = root.Q<ScrollView>("paper0").Query(className: "field").ToList().Count(f => f.worldBound.yMin >= page.yMin - 1f && f.worldBound.yMax <= page.yMax + 1f);
                Assert.That(whole, Is.GreaterThanOrEqualTo(4), $"whole fields of the passport in {layout}");
            }

            _rehearsal.EndFilm();
            Day.Change(view => view.Stamp = Verdict.Detain);
            yield return _rehearsal.Frames("21-big-stamp", ScreenLayout.Cover);
            Must(Day.Do(new Stamp(Verdict.Detain)));
            yield return _rehearsal.Frames("22-big-result", ScreenLayout.Cover);
            yield return AtTheBoard();
            yield return _rehearsal.Frames("23-big-board", ScreenLayout.Cover);
        }
        finally
        {
            Options.TextSize = before;
        }
    }

    [UnityTest]
    public IEnumerator EveryPageFitsInEveryLayout([Values(100, 130, 160, 200)] int textSize)
    {
        int before = Options.TextSize;
        var problems = new SortedSet<string>();
        try
        {
            Options.TextSize = textSize;
            yield return _rehearsal.Open(21);
            Day.View.Chapters.UnionWith(Enumerable.Range(0, 30));
            yield return LookAt("dawn", "", Pages.Rules);
            Must(Day.Do(new TakeSeal(0)));
            Must(Day.Do(new OpenPlatform()));
            yield return LookAt("platform", "");
            Must(Day.Do(new CallNextPassenger()));
            Must(Day.Do(new Weigh()));
            Must(Day.Do(new OpenBag()));
            Must(Day.Do(new TakeXRay()));
            PassengerView person = Day.Now.Desk.Passenger!;
            string[] papers = person.Documents.Select(d => Pages.OfPaper(d.Index)).ToArray();
            yield return LookAt("desk", papers.Concat(new[] { Pages.Said, Pages.Face, Pages.Scale, Pages.Bag, Pages.Plate, Pages.Rules }).ToArray());
            Day.Change(view => view.IsPrying = true);
            yield return LookAt("prying", Pages.Bag);
            Day.Change(view => view.LetGo());
            Day.Change(view => view.Toggle(person.Documents[0].Facts[0].Ref));
            yield return LookAt("one fact", papers[0]);
            Day.Change(view => view.Toggle(person.Documents[1].Facts[0].Ref));
            yield return LookAt("two facts", papers[1]);
            Day.Change(view =>
            {
                view.LetGo();
                view.Stamp = Verdict.Detain;
            });
            yield return LookAt("stamp without a claim", papers[0]);
            Must(Day.Do(new Cite(person.Documents[0].Facts[0].Ref, person.Documents[1].Facts[0].Ref)));
            Must(Day.Do(new Cite(person.Documents[0].Facts[5].Ref)));
            foreach (Verdict verdict in DeskPhase.Stamps)
            {
                Day.Change(view => view.Stamp = verdict);
                yield return LookAt("stamp " + verdict, papers[0]);
            }

            Must(Day.Do(new Stamp(Verdict.Refuse)));
            Day.FinishMotion();
            yield return LookAt("result", "");
            Day.Change(view => view.ResultsSeen = 1);
            while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
            {
                Must(Day.Do(new CallNextPassenger()));
                Must(Day.Do(new Stamp(Verdict.Pass)));
                Day.FinishMotion();
                Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
            }

            Must(Day.Do(new SendTrain()));
            Day.Change(view => view.Evidence = 0);
            yield return LookAt("pinning", Pages.Evidence, Pages.Seals, Pages.Patterns);
            Must(Day.Do(new PullLever()));
            Day.FinishMotion();
            yield return LookAt("flipping", Pages.Evidence, Pages.Maths);
            while (Day.Now.Board.Stage != BoardStage.Closed)
            {
                Must(Day.Do(new ScoreBoard()));
                if (Day.Now.Board.Stage == BoardStage.Pinning)
                {
                    Must(Day.Do(new PullLever()));
                }
            }

            Day.FinishMotion();
            Day.Change(view => view.Evidence = 0);
            yield return LookAt("closed", Pages.Evidence, Pages.Maths);
            Must(Day.Do(new LeaveBoard()));
            yield return LookAt("evening", Pages.Results, Pages.Patterns);
            Day.Screen.ShowOptions(true);
            yield return LookAt("options");
            Day.Screen.ShowOptions(false);
        }
        finally
        {
            Options.TextSize = before;
            _rehearsal.EndFilm();
        }

        Assert.That(problems, Is.Empty, string.Join("\n", problems));

        IEnumerator LookAt(string where, params string[] pages)
        {
            foreach (string page in pages.Length == 0 ? new[] { "" } : pages)
            {
                Day.View.Page = page;
                foreach (ScreenLayout layout in (ScreenLayout[])System.Enum.GetValues(typeof(ScreenLayout)))
                {
                    Day.Pretend(null);
                    yield return _rehearsal.LayOut(layout);
                    foreach (string problem in LayoutAudit.Of(Day.GetComponent<UIDocument>().rootVisualElement))
                    {
                        problems.Add(layout + ", " + where + (page.Length > 0 ? " " + page : "") + ": " + problem);
                    }
                }
            }
        }
    }

    private IEnumerator AtTheDesk()
    {
        yield return _rehearsal.Open(21);
        Must(Day.Do(new OpenPlatform()));
        Must(Day.Do(new CallNextPassenger()));
        Day.FinishMotion();
        yield return null;
        yield return null;
    }

    private IEnumerator AtTheBoard(ulong seed = 21)
    {
        yield return _rehearsal.Open(seed);
        Must(Day.Do(new OpenPlatform()));
        while (Day.Now.Desk.PassengersCalled < Day.Now.Desk.PassengersOnTrain)
        {
            Must(Day.Do(new CallNextPassenger()));
            Must(Day.Do(new Stamp(Verdict.Refuse)));
        }

        Must(Day.Do(new SendTrain()));
        Day.Change(view => view.ResultsSeen = Day.Now.Desk.Results.Count);
        Day.FinishMotion();
        yield return null;
        yield return null;
    }

    private Mesh[] Flaps() => Enumerable.Range(0, BoardGrid.Cells).Select(i => GameObject.Find("Flap " + i).GetComponent<MeshFilter>().sharedMesh).ToArray();

    private void TapBag()
    {
        Vector2 at = OnPanel(GameObject.Find("Bag").transform.position + (Vector3.up * 0.12f));
        Day.Touch.Down(1, at);
        Day.Touch.Up(1, at);
    }

    private Vector2 OnPanel(Vector3 place)
    {
        Vector3 view = Day.Camera.WorldToViewportPoint(place);
        Rect drawn = Day.Camera.rect;
        Rect all = Day.GetComponent<UIDocument>().rootVisualElement.worldBound;
        return new Vector2((drawn.x + (view.x * drawn.width)) * all.width, (1f - drawn.y - (view.y * drawn.height)) * all.height);
    }

    [UnityTest]
    public IEnumerator FilmTheBoard()
    {
        if (Rehearsal.FrameFolder == null)
        {
            yield break;
        }

        yield return AtTheBoard();
        _rehearsal.StartFilm("board");
        yield return _rehearsal.Film(8);
        Must(Day.Do(new PullLever()));
        yield return _rehearsal.Film(32);
        BoardPhase.TapCell(Day, 0);
        yield return _rehearsal.Film(4);
        Must(Day.Do(new Reflip()));
        yield return _rehearsal.Film(32);
        Must(Day.Do(new ScoreBoard()));
        yield return _rehearsal.Film(50);
        _rehearsal.EndFilm();
    }

    /// <summary>One picture every few frames of the moments that move, when frames are asked for.</summary>
    [UnityTest]
    public IEnumerator FilmTheDesk()
    {
        if (Rehearsal.FrameFolder == null)
        {
            yield break;
        }

        yield return _rehearsal.Open(21);
        _rehearsal.StartFilm("film");
        yield return _rehearsal.Film(24);
        Must(Day.Do(new OpenPlatform()));
        yield return _rehearsal.Film(110);
        Must(Day.Do(new CallNextPassenger()));
        yield return _rehearsal.Film(24);
        Must(Day.Do(new Weigh()));
        yield return _rehearsal.Film(24);
        Must(Day.Do(new OpenBag()));
        yield return _rehearsal.Film(18);
        Must(Day.Do(new Cut(FaceDirection.Right, 12, 20)));
        yield return _rehearsal.Film(18);
        Day.Change(view => view.Page = "paper0");
        yield return _rehearsal.Film(8);
        Day.Change(view => view.Stamp = Verdict.Refuse);
        yield return _rehearsal.Film(5);
        Must(Day.Do(new Stamp(Verdict.Refuse)));
        yield return _rehearsal.Film(26);
        _rehearsal.EndFilm();
    }

    private static Pose[] Poses() => new[] { "Bag", "Front", "needle", "arm" }
        .Select(name => GameObject.Find(name).transform).Select(t => new Pose(t.position, t.rotation)).ToArray();

    private static VoxelProp Prop(string name) => GameObject.Find(name).GetComponent<VoxelProp>();

    private static Vector3 Outward(FaceDirection side) => side switch
    {
        FaceDirection.Right => Vector3.right,
        FaceDirection.Left => Vector3.left,
        FaceDirection.Up => Vector3.up,
        FaceDirection.Down => Vector3.down,
        FaceDirection.Away => Vector3.forward,
        _ => Vector3.back,
    };

    private IEnumerator KillAndCompare()
    {
        ulong state = Day.Run.StateHash;
        byte[] view = Day.View.ToBytes();
        yield return _rehearsal.Reopen();
        Assert.That(Day.Run.StateHash, Is.EqualTo(state));
        Assert.That(Day.View.ToBytes(), Is.EqualTo(view));
    }

    private static void Must(Halt.Core.CommandResult result) => Assert.That(result.Accepted, Is.True, result.Rejection.ToString());
}
