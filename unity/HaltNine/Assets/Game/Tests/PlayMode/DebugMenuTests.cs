#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Halt.Core.Board;
using Halt.Core.Desk.Cases;
using Halt.Core.Flow;
using Halt.Debugging;
using HaltNine.Booth;
using HaltNine.Debugging;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>Opens the debug menu in the real scene and presses what is in it. Any console error fails a test.</summary>
public sealed class DebugMenuTests
{
    private readonly Rehearsal _rehearsal = new Rehearsal();
    private Touchscreen? _screen;
    private Keyboard? _keyboard;
    private InputSettings.BackgroundBehavior _background;
    private InputSettings.EditorInputBehaviorInPlayMode _editor;

    private DayScene Day => _rehearsal.Day;

    private static DebugTools Tools => DebugTools.Current!;

    [SetUp]
    public void StartFromTheUsualSettings()
    {
        Options.KeepInMemory();
        _background = InputSystem.settings.backgroundBehavior;
        _editor = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
    }

    [TearDown]
    public void GoBackToTheRealSettings()
    {
        Options.KeepInMemory(false);
        InputSystem.settings.backgroundBehavior = _background;
        InputSystem.settings.editorInputBehaviorInPlayMode = _editor;
        if (_screen != null)
        {
            InputSystem.RemoveDevice(_screen);
            _screen = null;
        }

        if (_keyboard != null)
        {
            InputSystem.RemoveDevice(_keyboard);
            _keyboard = null;
        }
    }

    [UnityTest]
    public IEnumerator EveryButtonWorksInTheSceneAndTheRealRunStaysAsItWas()
    {
        yield return Open();
        Day.Do(new OpenPlatform());
        Must("call");
        Day.Change(view => view.Page = "paper1");
        yield return null;
        Assert.That(Tools.Run("leave").Worked);
        byte[] real = _rehearsal.Storage.Read("run.hsav")!;
        ulong hash = Day.Run.StateHash;
        foreach (DebugButton button in DebugMenu.Tabs(Day.Words.Game, Day.Rules).SelectMany(tab => tab.Groups).SelectMany(group => group.Buttons))
        {
            Must("run 9; jump 2 train");
            DebugReply reply = Tools.Run(button.Line);
            Assert.That(reply.Text, Is.Not.Empty, button.Line);
            Assert.That(_rehearsal.Storage.Read("run.hsav"), Is.SameAs(real), button.Line);
            yield return null;
        }

        Must("leave");
        Assert.That(Day.Run.StateHash, Is.EqualTo(hash));
        Assert.That(Tools.TagText, Is.Empty);
    }

    [UnityTest]
    public IEnumerator ATestRunLeavesNoTraceAfterAKill()
    {
        yield return Open(isFirstRun: true);
        ulong hash = Day.Run.StateHash;
        Must("jump 3 board; win; next; next");
        Assert.That(Day.Now.Day, Is.EqualTo(4));
        Assert.That(Tools.TagText, Does.Contain("TEST RUN"));
        ulong debugHash = Day.Run.StateHash;
        ((IDesk)Day).StartAgain();
        Assert.That(Day.Run.Session.IsDebugRun, "a new run after a test run is a test run");
        Must("run 9; jump 4 dawn");
        ulong last = Day.Run.StateHash;
        yield return _rehearsal.Reopen();
        yield return null;
        yield return null;
        Assert.That(Day.Run.StateHash, Is.EqualTo(hash));
        Assert.That(Day.Now.Options.IsFirstRun);
        Assert.That(_rehearsal.Storage.Read("played-before"), Is.Null, "the first run must still teach");
        Must("resume");
        Assert.That(Day.Run.StateHash, Is.EqualTo(last).And.Not.EqualTo(debugHash));
    }

    [UnityTest]
    public IEnumerator LeavingATestRunBringsTheViewBack()
    {
        yield return Open();
        Day.Do(new OpenPlatform());
        Day.Do(new Halt.Core.Desk.CallNextPassenger());
        Day.Change(view => view.Page = "paper1");
        string name = Day.Now.Desk.Passenger!.Documents[0].Facts[0].Value.Text;
        Must("truth");
        Assert.That(Day.View.Page, Is.EqualTo("paper1"), "looking at the truth turns no page");
        Must("bring smuggler");
        Must("leave");
        Assert.That(Day.View.Page, Is.EqualTo("paper1"));
        Assert.That(Day.Now.Desk.Passenger!.Documents[0].Facts[0].Value.Text, Is.EqualTo(name));
    }

    [UnityTest]
    public IEnumerator TheMenuFitsEveryScreen()
    {
        yield return Open();
        Must("jump 2 train; bring something-hidden");
        var problems = new List<string>();
        foreach (ScreenLayout layout in new[] { ScreenLayout.Cover, ScreenLayout.Inner, ScreenLayout.HalfOpen, ScreenLayout.Mac })
        {
            yield return _rehearsal.LayOut(layout);
            Tools.Open(atConsole: false);
            foreach (string tab in new[] { "Go to", "Desk", "Board", "Picture", "Console" })
            {
                Tools.Panel!.ShowTab(tab);
                Tools.Panel.Press("truth");
                yield return null;
                yield return null;
                problems.AddRange(LayoutAudit.Of(Tools.Panel.Element).Select(problem => layout + ", " + tab + ": " + problem));
            }

            Tools.Close();
            _rehearsal.EndFilm();
        }

        Assert.That(problems, Is.Empty, string.Join("\n", problems));
        yield return _rehearsal.Frames("debug-0-tag");
        Tools.Open(atConsole: false);
        foreach (string tab in new[] { "Go to", "Desk", "Board", "Picture", "Console" })
        {
            Tools.Panel!.ShowTab(tab);
            Tools.Panel.Press("truth");
            yield return _rehearsal.Frames("debug-" + tab.Replace(" ", "").ToLowerInvariant());
        }
    }

    [UnityTest]
    public IEnumerator ThreeRestingFingersOpenItAndPressNothing()
    {
        yield return Open();
        _screen = InputSystem.AddDevice<Touchscreen>();
        yield return null;
        VisualElement main = Day.Root.Q(className: "main");
        Vector2 onButton = OnScreen(main.worldBound.center);
        Vector2 onStage = OnScreen(Day.Screen.Stage.worldBound.center);
        Vector2[] places = { onButton, onStage, onStage + new Vector2(60f, 0f) };

        yield return Hold(places, 0.3f);
        Assert.That(Tools.Panel!.IsOpen, Is.False, "a short touch is no sign");

        Phase before = Day.Now.Phase;
        yield return Hold(places, 1f);
        Assert.That(Tools.Panel.IsOpen);
        Assert.That(Day.Now.Phase, Is.EqualTo(before), "the button under the finger must not count as pressed");
        Tools.Close();
        yield return null;
        yield return Hold(new[] { onButton, onStage }, 1f);
        Assert.That(Tools.Panel.IsOpen, Is.False, "two fingers are no sign");

        // The same button by one finger, to be sure that these touches reach it at all.
        Must("jump dawn");
        yield return null;
        yield return null;
        yield return Hold(new[] { OnScreen(Day.Root.Q(className: "main").worldBound.center) }, 0.1f);
        Assert.That(Day.Now.Phase, Is.EqualTo(Phase.Train), "one finger presses it");
    }

    [UnityTest]
    public IEnumerator AfterTheMenuTheBoardStillTakesTaps()
    {
        yield return Open();
        _screen = InputSystem.AddDevice<Touchscreen>();
        Must("jump 2 board; evidence goods 9");
        yield return new WaitForSeconds(1.5f);
        Vector2 stage = OnScreen(Day.Screen.Stage.worldBound.center);
        yield return Hold(new[] { stage, stage + new Vector2(50f, 0f), stage - new Vector2(50f, 0f) }, 1f);
        Assert.That(Tools.Panel!.IsOpen);
        Tools.Close();
        yield return null;
        VisualElement main = Day.Root.Q(className: "main");
        Vector2 at = OnScreen(main.worldBound.center);
        yield return Hold(new[] { at }, 0.1f);
        Assert.That(Day.Now.Board.Stage, Is.EqualTo(BoardStage.Flipping), "tapped " + at + " on a screen of " + Screen.width + " x " + Screen.height +
            ", held by " + string.Join(", ", Enumerable.Range(0, PointerId.maxPointers).Select(i => Day.Root.panel.GetCapturingElement(i)).Where(e => e != null)) +
            ", there is " + Day.Root.panel.Pick(main.worldBound.center) + ", covered " + Day.Screen.IsCovered + ", showing " + Day.IsShowing);
        yield return new WaitForSeconds(4f);
        yield return Hold(new[] { (Vector2)Day.Camera.WorldToScreenPoint(GameObject.Find("Flap 0").transform.position) }, 0.1f);
        Assert.That(Day.Now.Board.Cells.Any(c => c.IsLocked), "a tap on a cell keeps it");
    }

    [UnityTest]
    public IEnumerator KeysOpenItAndNoStampRisesWhileItIsOpen()
    {
        yield return Open();
        Must("jump 2 train; call");
        _keyboard = InputSystem.AddDevice<Keyboard>();
        yield return null;
        yield return Press(Key.F1);
        Assert.That(Tools.Panel!.IsOpen);
        yield return Press(Key.Digit1);
        yield return Press(Key.Q);
        Assert.That(Day.View.Stamp, Is.Null);
        Assert.That(Day.Now.Desk.Passenger!.Weight, Is.Null);
        yield return Press(Key.Escape);
        Assert.That(Tools.Panel.IsOpen, Is.False);
        yield return Press(Key.Digit1);
        Assert.That(Day.View.Stamp, Is.EqualTo(Verdict.Pass), "and after it the keys work again");
        yield return Press(Key.Backquote);
        Assert.That(Tools.Panel.IsOpen);
        yield return Press(Key.Backquote);
        Assert.That(Tools.Panel.IsOpen, Is.False);
    }

    [UnityTest]
    public IEnumerator SpeedAndFrameRateShowInTheCorner()
    {
        yield return Open();
        Must("speed 50; fps");
        Assert.That(Time.timeScale, Is.EqualTo(0.5f));
        yield return new WaitForSecondsRealtime(1.3f);
        Assert.That(Tools.TagText, Does.Contain("50% speed").And.Contain("fps").And.Not.Contain("TEST RUN"));
        Must("speed 100");
        Assert.That(Tools.Run("speed 0").Worked, Is.False);
        Assert.That(Time.timeScale, Is.EqualTo(1f));
    }

    private static void Must(string line)
    {
        DebugReply reply = Tools.Run(line);
        Assert.That(reply.Worked, line + ": " + reply.Text);
    }

    private IEnumerator Open(bool isFirstRun = false)
    {
        yield return _rehearsal.Open(21, isFirstRun);
        yield return null;
        yield return null;
        Assert.That(Tools.Panel, Is.Not.Null);
    }

    /// <summary>From a place on the panel to one on the screen, which counts from below.</summary>
    private Vector2 OnScreen(Vector2 panel)
    {
        Rect all = Day.Root.worldBound;
        return new Vector2(panel.x / all.width * Screen.width, (1f - (panel.y / all.height)) * Screen.height);
    }

    private IEnumerator Hold(IReadOnlyList<Vector2> places, float seconds)
    {
        Send(places, TouchPhase.Began);
        yield return new WaitForSecondsRealtime(seconds);
        Send(places, TouchPhase.Ended);
        yield return null;
        yield return null;
        yield return null;
    }

    private void Send(IReadOnlyList<Vector2> places, TouchPhase phase)
    {
        for (int i = 0; i < places.Count; i++)
        {
            InputSystem.QueueStateEvent(_screen!, new TouchState { touchId = i + 1, position = places[i], phase = phase });

            // The Editor passes no touch on to the panels while it is in the background, so they get theirs directly.
            Rect all = Day.Root.worldBound;
            var touch = new Touch
            {
                fingerId = i,
                position = new Vector2(places[i].x / Screen.width * all.width, (1f - (places[i].y / Screen.height)) * all.height),
                phase = phase == TouchPhase.Began ? UnityEngine.TouchPhase.Began : UnityEngine.TouchPhase.Ended,
                tapCount = 1,
            };
            using EventBase sent = phase == TouchPhase.Began ? (EventBase)PointerDownEvent.GetPooled(touch) : PointerUpEvent.GetPooled(touch);
            Day.Root.panel.visualTree.SendEvent(sent);
        }
    }

    private IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(_keyboard!, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(_keyboard!, new KeyboardState());
        yield return null;
        yield return null;
    }
}
