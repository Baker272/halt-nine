#nullable enable
using System.Collections;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using HaltNine.Booth;
using NUnit.Framework;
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

    private static void Must(Halt.Core.CommandResult result) => Assert.That(result.Accepted, Is.True, result.Rejection.ToString());
}
