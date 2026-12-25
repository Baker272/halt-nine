#if HALT_SELF_PLAY
#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Desk.Facts;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using Halt.Core.Voxels;
using HaltNine.Stage;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Debug = UnityEngine.Debug;

namespace HaltNine.Booth
{
    /// <summary>
    /// Lets a built app test itself, for tools/mac/self_play.sh. It exists only in builds with
    /// HALT_SELF_PLAY. It taps through a day with a touch screen of its own, so every tap takes the
    /// whole way from the input system through the panels. Or it goes to one moment, notes what it
    /// sees and kills its own process, and the next start notes what came back.
    /// </summary>
    internal sealed class SelfPlay : MonoBehaviour
    {
        private const ulong Seed = 21;

        private readonly List<string> _problems = new List<string>();
        private readonly List<string> _focus = new List<string>();
        private string _folder = "";
        private DayScene _day = null!;
        private Touchscreen _screen = null!;
        private int _taps;
        private int _picture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            string? folder = Argument("-halt-folder");
            if (folder == null)
            {
                return;
            }

            // Never the run or the settings of a person.
            DayScene.StorageForTests = new DiskSaveStorage(Path.Combine(folder, "saves"));
            DayScene.SeedForTests = Seed;
            if (Argument("-halt-kill-at") != null)
            {
                // The cast of the first day ever is fixed, and its first person has nothing to claim.
                RunKeeper.MarkAsPlayed(DayScene.StorageForTests);
                DayScene.SeedForTests = SeedWithEvidence();
            }

            Options.KeepInMemory();
            AudioListener.volume = 0f;
            Application.runInBackground = true;
            var holder = new GameObject("Self Play");
            DontDestroyOnLoad(holder);
            holder.AddComponent<SelfPlay>()._folder = folder;
        }

        /// <summary>A run in which the claim of <see cref="Moments"/> earns Evidence. Which one does changes with the rules.</summary>
        private static ulong SeedWithEvidence()
        {
            GameRules rules = LoadedContent.Load().Rules;
            for (ulong seed = Seed; seed < Seed + 5000; seed++)
            {
                GameSession run = GameSession.Start(seed, rules);
                run.Execute(new OpenPlatform());
                run.Execute(new CallNextPassenger());
                PassengerView? person = run.Observe().Desk.Passenger;
                if (person == null || person.Documents.Count < 2)
                {
                    continue;
                }

                run.Execute(new Ask(person.Documents[0].Facts[0].Ref, person.Documents[1].Facts[0].Ref));
                run.Execute(new Cite(person.Documents[0].Facts[0].Ref, person.Documents[1].Facts[0].Ref));
                run.Execute(new Stamp(Verdict.Refuse));
                if (run.Observe().Flaps.Evidence.Count > 0)
                {
                    return seed;
                }
            }

            throw new InvalidOperationException("No run earns Evidence with the first claim. The moments of the self-play need another one.");
        }

        private static string? Argument(string name)
        {
            string[] all = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(all, name);
            return at >= 0 && at + 1 < all.Length ? all[at + 1] : null;
        }

        private IEnumerator Start()
        {
            Application.logMessageReceived += (text, _, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                {
                    _problems.Add("Log: " + text);
                }
            };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return null;
            yield return null;
            _day = FindAnyObjectByType<DayScene>();
            if (Argument("-halt-kill-at") is { } moment)
            {
                yield return KillAt(moment);
            }
            else if (Argument("-halt-note") is { } file)
            {
                Note(file);
                Application.Quit();
            }
            else
            {
                _screen = InputSystem.AddDevice<Touchscreen>();
                yield return PlayDay();
                File.WriteAllText(Path.Combine(_folder, "day.txt"), _taps + " taps, " + _problems.Count + " problems\n" + string.Join("\n", _problems) + "\nfocus: " + string.Join(", ", _focus) + "\n");
                Application.Quit(_problems.Count == 0 ? 0 : 1);
            }
        }

        // One day by touch.
        private IEnumerator PlayDay()
        {
            yield return Wait(1f);
            yield return Picture("dawn");
            yield return Tap("seal-offer", 0, () => _day.Now.Board.Rack.Count == 1);
            yield return Tap("main", 0, () => _day.Now.Phase == Phase.Train);
            int passengers = _day.Now.Desk.PassengersOnTrain;
            for (int i = 0; i < passengers; i++)
            {
                yield return Passenger(i);
            }

            yield return Tap("main", 0, () => _day.Now.Phase == Phase.Board);
            yield return Wait(1f);
            for (int pull = 0; _day.Now.Board.Stage != BoardStage.Closed && pull < 9; pull++)
            {
                yield return Pull(pull);
            }

            yield return Picture("closed");
            yield return Tap("main", 0, () => _day.Now.Phase == Phase.DayOver);
            yield return Wait(0.6f);
            yield return Picture("evening");
            yield return Tap("main", 0, () => _day.Now.Day == 2 && _day.Now.Phase == Phase.Dawn);
        }

        private IEnumerator Passenger(int index)
        {
            yield return Tap("main", 0, () => _day.Now.Desk.Passenger != null);
            yield return Wait(2.2f);
            yield return Picture("passenger" + index);
            yield return Tap("tab", 1, () => _day.View.Page == "paper1");
            yield return Tap("tab", 0, () => _day.View.Page == "paper0");
            yield return Flick();
            if (index == 0)
            {
                yield return HoldStill();
            }

            yield return CutOff(OnStage(_day.Booth.transform.TransformPoint(_day.Booth.Papers.StampPlace())), index % 2);
            yield return Tap("tool", 0, () => _day.Now.Desk.Passenger!.Weight != null);
            yield return Wait(1.6f);
            yield return Tap("tool", 1, () => _day.Now.Desk.Passenger!.Bag.Opened != null);
            yield return Wait(1.2f);
            if (index % 2 == 0)
            {
                yield return Tap("tool", 2, () => _day.Now.Desk.Passenger!.Plate != null);
                yield return Wait(1f);
                yield return Touch(MiddleOf(All("slice-bar")[0]), () => _day.View.Slice >= 0, "the slices");
                yield return Picture("plate" + index);
            }
            else
            {
                yield return Tap("tool", 3, () => _day.View.IsPrying);
                yield return Wait(0.8f);
                yield return Touch(OnStage(BagSide()), () => _day.Now.Desk.Passenger!.Bag.Cuts.Count == 1, "a cut");
                yield return Wait(1.5f);
                yield return Picture("cut" + index);
            }

            yield return Tap("tab", 0, () => _day.View.Page == "paper0");
            yield return Tap("field", 0, () => _day.View.First != null);
            yield return Tap("tab", 1, () => _day.View.Page == "paper1");
            yield return Tap("field", 0, () => _day.View.Second != null);
            yield return Picture("thread" + index);
            yield return Tap("action", 1, () => _day.Now.Desk.Passenger!.Citations.Count == 1);
            int stamp = StampFor(index);
            yield return Tap("stamp", stamp, () => _day.View.Stamp != null);
            yield return Wait(0.5f);
            int before = _day.Now.Desk.Results.Count;
            yield return Tap("stamp", stamp, () => _day.Now.Desk.Results.Count == before + 1);
            yield return Wait(1.2f);
            yield return Picture("result" + index);
            yield return Tap("main", 0, () => _day.View.ResultsSeen == before + 1);
        }

        /// <summary>Every stamp that is in use gets its turn.</summary>
        private int StampFor(int passenger)
        {
            int[] inUse = Enumerable.Range(0, _day.Now.Desk.Stamps.Count).Where(i => _day.Now.Desk.Stamps[i].IsInUse).ToArray();
            return inUse[passenger % inUse.Length];
        }

        private void OnApplicationFocus(bool isFocused) => _focus.Add(Time.realtimeSinceStartup.ToString("0.0") + (isFocused ? " in front" : " not in front"));

        private IEnumerator Pull(int pull)
        {
            if (_day.Now.Flaps.Evidence.Count > 0 && All("tab").Count > 0)
            {
                yield return Tap("tab", 0, () => _day.View.Page == Pages.Evidence || _day.View.Page.Length == 0);
                yield return Tap("evidence", 0, () => _day.View.Evidence == 0);
                yield return Tap("suit", 1, () => _day.View.Suit == Suit.Goods);
                yield return Touch(OnStage(CellMiddle(7)), () => _day.Now.Board.Cells[7].IsPinned, "a pin");
            }

            if (pull == 0)
            {
                Vector2 lever = OnStage(GameObject.Find("arm").GetComponent<MeshRenderer>().bounds.center);
                yield return Drag(lever, lever + (Vector2.down * 160f * Scale), 0.7f);
                Check(_day.Now.Board.Stage == BoardStage.Flipping, "the lever was pulled down and nothing happened");
            }
            else
            {
                yield return Tap("main", 0, () => _day.Now.Board.Stage == BoardStage.Flipping);
            }

            yield return Wait(3.4f);
            yield return Picture("pull" + pull);
            yield return Touch(OnStage(CellMiddle(0)), () => _day.Now.Board.Cells[0].IsLocked, "a lock");
            if (_day.Now.Board.ReflipsLeft > 0)
            {
                IReadOnlyList<CellView> shown = _day.Now.Board.Cells;
                yield return Tap("main", 0, () => _day.Now.Board.Cells != shown);
                yield return Wait(3.4f);
            }

            int before = _day.Now.Board.Results.Count;
            yield return Tap(_day.Now.Board.ReflipsLeft > 0 ? "quiet" : "main", 0, () => _day.Now.Board.Results.Count == before + 1);
            yield return Wait(1f);
            yield return Picture("count" + pull);
            yield return Wait(7f);
        }

        /// <summary>Throws the topmost paper a little to the side.</summary>
        /// <summary>A finger rests on a paper for longer than any tap, and then pulls it along.</summary>
        private IEnumerator HoldStill()
        {
            Vector2 at = OnStage(_day.Booth.transform.TransformPoint(_day.Booth.Papers.StampPlace()));
            int x = _day.Booth.Papers.Save().Last().X;
            _taps++;
            Send(at, UnityEngine.InputSystem.TouchPhase.Began);
            yield return Wait(3f);
            for (int i = 1; i <= 12; i++)
            {
                Send(at + (new Vector2(5f * i, 0f) * Scale), UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                yield return null;
            }

            yield return Wait(0.3f);
            Check(_day.Booth.Papers.Save().Last().X != x, "a paper was held still for three seconds and then did not follow");
            Send(at + (new Vector2(60f, 0f) * Scale), UnityEngine.InputSystem.TouchPhase.Ended);
            yield return Wait(0.7f);

            // On a stamp a rest is a question and not a tap, however long it takes.
            Vector2 stamp = MiddleOf(All("stamp")[0]);
            _taps++;
            Send(stamp, UnityEngine.InputSystem.TouchPhase.Began);
            yield return Wait(1f);
            Check(All("toast-on").Count == 1, "a long press on a stamp explained nothing");
            yield return Wait(2f);
            Send(stamp, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return Wait(0.2f);
            Check(_day.View.Stamp == null, "a long press picked the stamp up");
        }

        /// <summary>
        /// A touch that never ends, as when a call comes in or the phone is folded with a finger on it. What
        /// comes next has to work as if nothing had happened.
        /// </summary>
        private IEnumerator CutOff(Vector2 at, int kind)
        {
            _taps++;
            Send(at, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            Send(at + (Vector2.right * 8f * Scale), UnityEngine.InputSystem.TouchPhase.Moved);
            yield return null;
            switch (kind)
            {
                case 0:
                    InputSystem.ResetDevice(_screen, alsoResetDontResetControls: true);
                    break;
                default:
                    InputSystem.RemoveDevice(_screen);
                    yield return null;
                    _screen = InputSystem.AddDevice<Touchscreen>();
                    break;
            }

            yield return Wait(0.3f);
        }

        private IEnumerator Flick()
        {
            Vector3 paper = _day.Booth.transform.TransformPoint(_day.Booth.Papers.StampPlace());
            int x = _day.Booth.Papers.Save().Last().X;
            Vector2 at = OnStage(paper);
            yield return Drag(at, at + (new Vector2(-46f, 8f) * Scale), 0.12f);
            yield return Wait(0.7f);
            Check(_day.Booth.Papers.Save().Last().X != x, "a paper was flicked and lies where it was");
        }

        private IEnumerator Tap(string look, int index, Func<bool> worked)
        {
            List<VisualElement> found = All(look);
            if (index >= found.Count)
            {
                Check(false, "there is no " + look + " " + index);
                yield break;
            }

            if (found[index].GetFirstAncestorOfType<ScrollView>() is { } scroll)
            {
                scroll.ScrollTo(found[index]);
                yield return null;
                yield return null;
            }

            yield return Touch(MiddleOf(found[index]), worked, look + " " + index);
        }

        private IEnumerator Touch(Vector2 at, Func<bool> worked, string what)
        {
            _taps++;
            Send(at, UnityEngine.InputSystem.TouchPhase.Began);
            yield return Wait(0.06f);
            Send(at, UnityEngine.InputSystem.TouchPhase.Ended);
            for (float waited = 0f; waited < 1f && !worked(); waited += Time.unscaledDeltaTime)
            {
                yield return null;
            }

            Check(worked(), "a tap on " + what + " did nothing, in " + _day.Now.Phase);
            yield return Wait(0.15f);
        }

        private IEnumerator Drag(Vector2 from, Vector2 to, float seconds)
        {
            _taps++;
            Send(from, UnityEngine.InputSystem.TouchPhase.Began);
            yield return null;
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                Send(Vector2.Lerp(from, to, time / seconds), UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
            }

            Send(to, UnityEngine.InputSystem.TouchPhase.Ended);
            yield return Wait(0.2f);
        }

        private void Send(Vector2 at, UnityEngine.InputSystem.TouchPhase phase) =>
            InputSystem.QueueStateEvent(_screen, new TouchState { touchId = _taps, phase = phase, position = at });

        private List<VisualElement> All(string look) => Root.Query(className: look).Where(e => e.resolvedStyle.display != DisplayStyle.None).ToList();

        private VisualElement Root => _day.GetComponent<UIDocument>().rootVisualElement;

        private float Scale => UnityEngine.Screen.height / Root.worldBound.height;

        private Vector2 MiddleOf(VisualElement element)
        {
            Vector2 middle = element.worldBound.center;
            return new Vector2(middle.x * Scale, UnityEngine.Screen.height - (middle.y * Scale));
        }

        private Vector2 OnStage(Vector3 place) => _day.Camera.WorldToScreenPoint(place);

        private static Vector3 BagSide()
        {
            Bounds bag = GameObject.Find("Bag").GetComponent<MeshRenderer>().bounds;
            return new Vector3(bag.center.x, bag.max.y - (bag.size.y * 0.3f), bag.min.z);
        }

        private static Vector3 CellMiddle(int cell) => GameObject.Find("Flap " + cell).transform.position;

        private void Check(bool isFine, string problem)
        {
            if (!isFine)
            {
                _problems.Add(problem + (Application.isFocused ? "" : ", not in front") + ", at " + Time.realtimeSinceStartup.ToString("0.0"));
            }
        }

        private IEnumerator Picture(string name)
        {
            if (Argument("-halt-pictures") != null)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(_folder, (_picture++).ToString("00") + "-" + name + ".png"));
                yield return null;
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }

        // One kill.
        private IEnumerator KillAt(string name)
        {
            foreach ((string moment, Action act, float after) in Moments())
            {
                act();
                if (moment == name)
                {
                    yield return new WaitForSecondsRealtime(after);
                    Note(Path.Combine(_folder, "before.txt"));

                    // The same as kill -9: nothing gets to tidy up.
                    Process.GetCurrentProcess().Kill();
                    yield break;
                }

                _day.FinishMotion();
                yield return null;
            }

            Debug.LogError("There is no moment called " + name);
            Application.Quit(1);
        }

        /// <summary>Every step of a day, and how long after it the kill comes. Short times are in the middle of a movement.</summary>
        private IEnumerable<(string Name, Action Act, float After)> Moments()
        {
            yield return ("dawn", () => { }, 0.5f);
            yield return ("dawn-seal", () => _day.Do(new TakeSeal(0)), 0.3f);
            yield return ("platform", () => _day.Do(new OpenPlatform()), 0.3f);
            yield return ("bag-falling", () => _day.Do(new CallNextPassenger()), 0.75f);
            yield return ("passenger-still", () => { }, 0.5f);
            yield return ("bag-lifted-to-scale", () => _day.Do(new Weigh()), 0.25f);
            yield return ("needle-swinging", () => { }, 0.8f);
            yield return ("front-swinging", () => _day.Do(new OpenBag()), 0.2f);
            yield return ("plate-lighting-up", () => _day.Do(new TakeXRay()), 0.1f);
            yield return ("slice", () => ((IDesk)_day).LookThrough(400), 0.2f);
            yield return ("rulebook", () => _day.Change(v => v.Page = Pages.Rules), 0.2f);
            yield return ("pry-bar-in-hand", () => DeskPhase.PickUpPryBar(_day), 0.2f);
            yield return ("pieces-falling", () => _day.Do(new Cut(FaceDirection.Right, 12, 20)), 0.2f);
            yield return ("pieces-still", () => { }, 2.5f);
            yield return ("one-fact", () => _day.Change(v => v.Toggle(Paper(0))), 0.2f);
            yield return ("two-facts", () => _day.Change(v => v.Toggle(Paper(1))), 0.1f);
            yield return ("asked", () => _day.Do(new Ask(Paper(0), Paper(1))), 0.2f);
            yield return ("claimed", () => _day.Do(new Cite(Paper(0), Paper(1))), 0.2f);
            foreach (Verdict verdict in DeskPhase.Stamps)
            {
                yield return ("stamp-" + verdict.ToString().ToLowerInvariant() + "-in-hand", () => _day.Change(v => v.Stamp = verdict), 0.2f);
            }

            yield return ("stamp-coming-down", () => _day.Do(new Stamp(Verdict.Refuse)), 0.15f);
            yield return ("result-card", () => { }, 0.3f);
            yield return ("nobody-at-the-desk", () => _day.Change(v => v.ResultsSeen++), 0.3f);
            yield return ("papers-sliding", () => _day.Do(new CallNextPassenger()), 0.15f);
            yield return ("second-stamped", () => _day.Do(new Stamp(Verdict.Pass)), 0.5f);
            yield return ("board", () =>
            {
                _day.Change(v => v.ResultsSeen = _day.Now.Desk.Results.Count);
                _day.Do(new SendTrain());
                _day.Change(v => v.ResultsSeen = _day.Now.Desk.Results.Count);
            }, 0.4f);
            yield return ("evidence-in-hand", () =>
            {
                Expect(_day.Now.Flaps.Evidence.Count > 0, "there is Evidence to pick up");
                _day.Change(v =>
                {
                    v.Evidence = 0;
                    v.Suit = _day.Now.Flaps.Evidence[0].Suit;
                });
            }, 0.2f);
            yield return ("pinned", () =>
            {
                _day.Do(new Pin(0, 7, _day.Now.Flaps.Evidence[0].Suit));
                Expect(_day.Now.Board.Cells[7].IsPinned, "the Evidence is on the Board");
            }, 0.2f);
            yield return ("lever-half-down", () => _day.Booth.PullLeverBy(0.2f), 0.1f);
            yield return ("flaps-turning", () => _day.Do(new PullLever()), 0.6f);
            yield return ("flap-kept", () => _day.Do(new SetLock(0, true)), 0.2f);
            yield return ("second-wave", () => _day.Do(new Reflip()), 0.3f);
            yield return ("counting", () => _day.Do(new ScoreBoard()), 0.4f);
            yield return ("closed", () =>
            {
                while (_day.Now.Board.Stage != BoardStage.Closed)
                {
                    _day.Do(new PullLever());
                    _day.Do(new ScoreBoard());
                }
            }, 0.3f);
            yield return ("evening", () => _day.Do(new LeaveBoard()), 0.3f);
            yield return ("next-dawn", () => _day.Do(new EndDay()), 0.3f);

            FactRef Paper(int index) => _day.Now.Desk.Passenger!.Documents[index].Facts[0].Ref;
        }

        /// <summary>A moment that never came about proves nothing, so the app ends without the kill.</summary>
        private static void Expect(bool isSo, string what)
        {
            if (!isSo)
            {
                Debug.LogError("Not so: " + what);
                Environment.Exit(3);
            }
        }

        /// <summary>What has to be the same after a kill: the state, what the player had open, and where still things lie.</summary>
        private void Note(string file)
        {
            var lines = new List<string>
            {
                "state " + _day.Run.StateHash.ToString("x16"),
                "phase " + _day.Now.Phase,
                "page " + _day.View.Page,
                "facts " + _day.View.First + " " + _day.View.Second,
                "stamp " + _day.View.Stamp,
                "prying " + _day.View.IsPrying,
                "seen " + _day.View.ResultsSeen,
                "slice " + _day.View.Slice,
                "evidence " + _day.View.Evidence + " " + _day.View.Suit,
            };
            if (_day.View.Papers is { Count: > 0 } papers)
            {
                lines.Add("papers " + string.Join(" ", papers.Select(p => p.Document + ":" + p.X + ":" + p.Z + ":" + p.Turn)));
            }

            if (_day.View.Pieces is { Count: > 0 } pieces)
            {
                lines.Add("pieces " + pieces.Count);
            }

            File.WriteAllLines(file, lines);
        }
    }
}
#endif
