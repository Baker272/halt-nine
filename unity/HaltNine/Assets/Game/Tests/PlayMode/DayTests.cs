#nullable enable
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Voxels;
using HaltNine.Booth;
using HaltNine.Voxel;
using HaltNine.Voxel.Bodies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Plays the real scene through its own commands. Any console error fails a test.</summary>
public sealed class DayTests
{
    private readonly Rehearsal _rehearsal = new Rehearsal();

    private DayScene Day => _rehearsal.Day;

    [UnityTest]
    public IEnumerator OnePassengerFromArrivalToStamp()
    {
        yield return _rehearsal.Open(21);
        yield return _rehearsal.Frames("01-dawn", ScreenLayout.Cover, ScreenLayout.Mac);
        Must(Day.Do(new TakeSeal(0)));
        Must(Day.Do(new OpenPlatform()));
        yield return _rehearsal.Frames("02-train", ScreenLayout.Cover);
        Must(Day.Do(new CallNextPassenger()));
        yield return _rehearsal.Frames("03-passenger");
        Must(Day.Do(new Weigh()));
        Must(Day.Do(new OpenBag()));
        yield return _rehearsal.Frames("04-open");
        Must(Day.Do(new TakeXRay()));
        yield return _rehearsal.Frames("05-plate", ScreenLayout.Cover, ScreenLayout.Inner);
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
            Assert.That(Day.Booth.Bag.TryTap(ray, out Cut cut, out _), Is.True, side.ToString());
            Assert.That((cut.Face, cut.U, cut.V), Is.EqualTo((side, u, v)));
        }

        // The front lies on the desk now, with its outer side down. A tap on it is still a cut into the front.
        Must(Day.Do(new OpenBag()));
        Day.FinishMotion();
        VoxelProp front = Prop("Front");
        VoxelBox box = Day.Now.Desk.Passenger!.Bag.Front[0];
        var middle = new Vector3(front.Volume.SizeX / 2 + 0.5f, front.Volume.SizeY / 2 + 0.5f, front.Volume.SizeZ);
        Assert.That(Day.Booth.Bag.TryTap(new Ray(front.ToScene(middle) + Vector3.up, Vector3.down), out Cut onFront, out _), Is.True);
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
        Assert.That(_rehearsal.Storage.Read("run.hsav"), Is.EqualTo(newer));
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
        Must(Day.Do(new OpenPlatform()));
        _rehearsal.StartFilm("film");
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
