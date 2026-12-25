#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Halt.Core;
using Halt.Core.Board;
using Halt.Core.Commands;
using Halt.Core.Desk;
using Halt.Core.Desk.Cases;
using Halt.Core.Events;
using Halt.Core.Flow;
using Halt.Core.Rules;
using Halt.Core.Saves;
using HaltNine.Stage;
using HaltNine.Voxel.Bodies;
using HaltNine.Voxel.Look;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// The game: one booth, one camera, one screen. Taps and keys come in here and nowhere else, turn
    /// into commands, and what the Observation says afterwards is drawn. Events only choose what to
    /// open next.
    /// </summary>
    public sealed partial class DayScene : MonoBehaviour, IDesk
    {
        private const float StampSteadyAfter = 0.35f;
        private const float SaveSliceAfter = 0.15f;

        [SerializeField] private BoothLook look = null!;
        [SerializeField] private Camera boothCamera = null!;
        [SerializeField] private UIDocument document = null!;

        private Shelf _shelf = null!;
        private RunKeeper _run = null!;
        private BoothSet _booth = null!;
        private BoothCamera _camera = null!;
        private Focus _focus = null!;
        private BoothScreen _screen = null!;
        private ScreenShape _shape;
        private ScreenShape? _fixedShape;
        private Rect _framedFor;
        private Shot _framedShot;
        private float _framedAspect;
        private StepLoop _steps = null!;
        private Shows _shows = null!;
        private Foley _foley = null!;
        private StageTouch _touch = null!;
        private float _stampRaisedAt;
        private float _saveViewAt = float.MaxValue;
        private bool _wasAtRest = true;

        /// <summary>Tests put their own storage here before the scene starts.</summary>
        internal static ISaveStorage? StorageForTests { get; set; }

        internal static ulong? SeedForTests { get; set; }

        public Observation Now => _run.Now;

        internal ViewState View { get; private set; } = null!;

        ViewState IDesk.View => View;

        internal Words Words { get; private set; } = null!;

        Words IDesk.Words => Words;

        public GameRules Rules => _shelf.Content.Rules;

        internal BoothSet Booth => _booth;

        internal Sounds Sounds { get; private set; } = null!;

        internal Camera Camera => boothCamera;

        internal RunKeeper Run => _run;

        private static ulong NewSeed => BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);

        // A tap while something is still being shown only ends the show. What it was aimed at may be gone.
        void IDesk.Do(Command command)
        {
            if (!EndShow())
            {
                Do(command);
            }
        }

        void IDesk.Change(Action<ViewState> change)
        {
            if (!EndShow())
            {
                Change(change);
            }
        }

        /// <summary>The second tap of a quick double tap is no decision.</summary>
        bool IDesk.IsStampSteady => IsStampSteady;

        internal bool IsStampSteady => Time.unscaledTime - _stampRaisedAt >= StampSteadyAfter;

        internal StageTouch Touch => _touch;

        internal BoothScreen Screen => _screen;

        void IDesk.LookThrough(int slice)
        {
            View.Slice = slice;
            _saveViewAt = Time.unscaledTime + SaveSliceAfter;
            DrawBooth(atOnce: false);
        }

        void IDesk.Explain(string text) => _screen.Say(text);

        Texture2D IDesk.Photograph(string hat, string scar) => _booth.Portraits.Picture(Now.Desk.Passenger!.BodyId, hat, scar);

        void IDesk.StartAgain()
        {
            _run.StartAgain(NewSeed);
            View = ViewState.From(null, Now);
            _screen.ForgetPlaces();
            Draw(atOnce: false);
        }

        internal CommandResult Do(Command command)
        {
            _shows.Skip();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            CommandResult result = _run.Do(command);
            if (!result.Accepted)
            {
                _screen.Say(Words.Game.Refusal(result.Rejection));
                return result;
            }

            View.Papers = null;
            View.Pieces = null;
            FlapsFlipped? flipped = null;
            PullScored? scored = null;
            BoardClosed? closed = null;
            foreach (GameEvent happened in result.Events)
            {
                Follow(happened);
                _foley.Follow(happened);
                flipped ??= happened as FlapsFlipped;
                scored ??= happened as PullScored;
                closed ??= happened as BoardClosed;
            }

            if (command is Stamp stamp)
            {
                // The old picture stays until the stamp has come down on it.
                _shows.Stamp(stamp.Verdict);
            }
            else if (flipped != null && !Options.ReducedMotion)
            {
                _shows.Wave(flipped, Now.Board);
                FrameBooth(atOnce: false);
            }
            else if (scored != null)
            {
                _shows.Count(scored, closed);
                FrameBooth(atOnce: false);
            }
            else
            {
                Draw(atOnce: false);
                if (Options.ReducedMotion)
                {
                    // Pieces lie still where they come down.
                    SettlePieces();
                    if (flipped != null)
                    {
                        _foley.FlapsChanged(flipped.Cells.Count);
                    }
                }
            }

            LogWork(command.GetType().Name + " to new picture", watch);
            SaveView();
            return result;
        }

        internal void Change(Action<ViewState> change)
        {
            _shows.Skip();
            Verdict? stampBefore = View.Stamp;
            bool wasSending = View.IsSendingTrain;
            bool wasLinked = View.Second != null;
            change(View);
            if (View.Stamp != stampBefore && View.Stamp != null)
            {
                _stampRaisedAt = Time.unscaledTime;
                _foley.StampRaised();
            }
            else if (View.IsSendingTrain && !wasSending)
            {
                // The second tap of a hasty double tap must not answer the question.
                _stampRaisedAt = Time.unscaledTime;
            }

            View.ThreadIsNew = View.Second != null && !wasLinked;
            if (View.ThreadIsNew)
            {
                _foley.ThreadPulled();
            }

            Draw(atOnce: false);
            SaveView();
        }

        /// <summary>Tests give the screen a size this computer does not have.</summary>
        internal void Pretend(ScreenShape? shape)
        {
            _fixedShape = shape;
            FitScreen();
        }

        /// <summary>A stamp, a wave or a count-up is running.</summary>
        internal bool IsShowing => _shows.IsRunning;

        internal Shows Shows => _shows;

        internal void FinishMotion()
        {
            _shows.Skip();
            _booth.Finish();
            SettlePieces();
            _camera.Finish();
            _focus.Tick(1f);
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            _shelf = new Shelf(LoadedContent.Load(), look);
            Words = new Words(_shelf.Content);
            StepLoop steps = gameObject.AddComponent<StepLoop>();
            try
            {
                _run = new RunKeeper(
                    Rules, StorageForTests ?? new DiskSaveStorage(Path.Combine(Application.persistentDataPath, "saves")), SeedForTests ?? NewSeed);
            }
            catch (SaveException e) when (e.Problem == SaveProblem.TooNew)
            {
                enabled = false;
                VisualElement only = Make.Box("notice").Holding(Make.Text(Words.Ui("save.too_new"), "hint"));
                document.rootVisualElement.AddToClassList("screen");
                document.rootVisualElement.Add(only);
                return;
            }

            View = ViewState.From(_run.ViewData, Now);
            StartLog();
            _booth = BoothSet.Create(_shelf, steps, transform);
            _camera = new BoothCamera(boothCamera);
            _focus = new Focus(transform);
            _booth.Shaken += _camera.Shake;
            _steps = steps;
        }

        private void Start()
        {
            if (_run == null)
            {
                return;
            }

            _screen = new BoothScreen(document.rootVisualElement, this, what => _foley.Tapped(what));
            Sounds = Sounds.Create(transform);
            _foley = new Foley(Sounds, _booth, Rules.Materials);
            _shows = new Shows(_booth, _screen, _foley, Words, () => _screen.Draw(), () => Draw(atOnce: false));
            _touch = new StageTouch(_screen.Stage, _booth, RayThrough)
            {
                IsBlocked = () => _screen.IsCovered || (_camera.IsMoving && !_shows.IsRunning),
                CanGrabPapers = () => Now.Phase == Phase.Train && !View.IsPrying && !_shows.IsRunning,
                CanPullLever = () => Now.Phase == Phase.Board && Now.Board.Stage == BoardStage.Pinning && !_shows.IsRunning,
                Tapped = TapStage,
                LeverMoved = _foley.LeverStrains,
                LeverPulled = () => Do(new PullLever()),
            };
            FitScreen();
            Draw(atOnce: true);
            if (_run.LostOldRun)
            {
                _screen.Say(Words.Ui("save.unreadable"));
            }
        }

        private void Update()
        {
            FitScreen();
            LogFrame();
            _camera.Tick(Time.deltaTime);
            _focus.Tick(Time.deltaTime);
            FrameBooth(atOnce: false);
            ReadKeys();
            _shows.Tick(Time.deltaTime);

            // The slider moves in every frame, so its place is saved once it rests.
            if (Time.unscaledTime >= _saveViewAt)
            {
                SaveView();
            }

            // Where loose things lie is only worth saving once they lie still.
            bool isAtRest = _booth.IsAtRest;
            if (isAtRest && !_wasAtRest)
            {
                SaveView();
            }

            _wasAtRest = isAtRest;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _run != null)
            {
                _touch?.Forget();
                WriteLog();
                SaveView();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            // Whatever finger was down when the screen went away is not there any more. Without this the
            // first tap after coming back is taken for the end of the old one.
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Touchscreen)
                {
                    InputSystem.ResetDevice(device);
                }
            }

            if (!focused)
            {
                _touch?.Forget();
                SaveView();
            }
        }

        private void OnDestroy() => _shelf?.Dispose();

        /// <summary>Opens the page that something new is on. The rest of the view follows from the state.</summary>
        private void Follow(GameEvent happened)
        {
            switch (happened)
            {
                case PassengerCalled _:
                    View.LetGo();
                    View.Page = Pages.OfPaper(0);
                    View.IsFolded = false;
                    View.Slice = -1;
                    _screen.ForgetPlaces();
                    break;
                case BagWeighed _:
                    View.Page = Pages.Scale;
                    break;
                case BagOpened _:
                    View.Page = Pages.Bag;
                    break;
                case XRayTaken _:
                    View.Page = Pages.Plate;
                    View.Slice = -1;
                    break;
                case BagWasCut _:
                    View.IsPrying = false;
                    View.Page = Pages.Bag;
                    break;
                case QuestionAnswered _:
                    View.Page = Pages.Said;
                    break;
                case CitationsChanged _:
                    View.First = null;
                    View.Second = null;
                    break;
                case PassengerStamped _:
                    View.LetGo();
                    break;
                case PhaseStarted started:
                    View.LetGo();
                    View.Page = "";
                    View.Evidence = null;
                    if (started.Phase == Phase.Dawn)
                    {
                        View.ResultsSeen = 0;
                    }

                    break;
                case EvidencePinned _:
                    View.Evidence = null;
                    break;
                case FlapsFlipped flipped when flipped.Reflip == 0:
                    View.Evidence = null;

                    // The Maths page of the last pull would give away what this one is worth.
                    View.Page = Pages.Evidence;
                    _booth.ThrowLever();
                    _foley.LeverPassedNotch();
                    break;
                case PullScored _:
                    View.Page = Pages.Maths;
                    break;
                case BoardClosed _:
                    View.Evidence = null;
                    break;
            }
        }

        private void SaveView()
        {
            _saveViewAt = float.MaxValue;
            if (_run != null && View != null && _booth != null)
            {
                if (_booth.IsAtRest && Now.Desk.Passenger != null)
                {
                    View.Papers = _booth.Papers.Save();
                    View.Pieces = _booth.Pieces.Save();
                }

                _run.SaveView(View.ToBytes());
            }
        }

        // Only builds with HALT_PLAY_LOG have a body for these. In all others the calls are not even compiled.
        partial void StartLog();

        partial void LogFrame();

        partial void LogWork(string work, System.Diagnostics.Stopwatch watch);

        partial void WriteLog();

        private bool EndShow()
        {
            bool wasRunning = _shows.IsRunning;
            _shows.Skip();
            return wasRunning;
        }

        private void SettlePieces()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            bool wasMoving = _steps.IsAnythingAwake;
            _steps.SettleNow();
            if (wasMoving)
            {
                LogWork("SettleNow with " + _booth.Pieces.InUse.Count() + " pieces", watch);
            }
        }

        private void FitScreen()
        {
            ScreenShape shape = _fixedShape ?? ScreenShape.Now();
            if (_screen == null || shape.SameAs(_shape))
            {
                return;
            }

            _shape = shape;
            document.panelSettings.scale = shape.Scale;
            _screen.Arrange(shape);
            _screen.Draw();
        }

        private void Draw(bool atOnce)
        {
            _screen.Draw();
            View.ThreadIsNew = false;
            _foley.SetRoom(Now, View);
            DrawBooth(atOnce);
        }

        private void DrawBooth(bool atOnce)
        {
            _booth.Person.ReducedMotion = Options.ReducedMotion;
            PassengerView? person = Now.Desk.Passenger;
            _booth.Show(person, View, atOnce);
            if (Now.DayEnd?.BestPull is { } best && Now.Phase != Phase.Board)
            {
                _booth.Board.ShowBest(Now.Board, best);
            }
            else
            {
                _booth.Board.Show(Now.Board, CellsThatScore(), atOnce);
            }

            _booth.Find.Show(ClosedCaseOnShow(), atOnce);
            _booth.Outside.Show(Now, atOnce);
            _booth.Slate.Show(Now.Desk.Tally, Now.Desk.MissesTheLast);
            _booth.Daylight?.Show(Now.Phase, person != null, atOnce);
            _booth.Tray.Show(Now.Flaps.Evidence, Now.Board, atOnce);
            FrameBooth(atOnce);
        }

        /// <summary>The case whose card lies open, when the rules let its bag be seen.</summary>
        private ClosedCaseView? ClosedCaseOnShow()
        {
            if (Now.Desk.Passenger != null || View.ResultsSeen >= Now.Desk.Results.Count)
            {
                return null;
            }

            int person = Now.Desk.Results[View.ResultsSeen].PersonId;
            return Now.Desk.ClosedCases.FirstOrDefault(closed => closed.Result.PersonId == person);
        }

        private HashSet<int> CellsThatScore()
        {
            var cells = new HashSet<int>();
            if (Now.Board.Preview is { } preview)
            {
                foreach (ScoreStep step in preview.Steps)
                {
                    if (step.Kind == ScoreStepKind.Pattern)
                    {
                        cells.UnionWith(step.Cells);
                    }
                }
            }

            return cells;
        }

        private Shot ShotNow() => Now.Phase switch
        {
            _ when _shows.IsAtTheBoard => Shot.Board,
            Phase.Board => Now.Board.Stage == BoardStage.Pinning ? Shot.Lever : Shot.Board,
            _ when Now.DayEnd?.BestPull != null => Shot.Board,
            Phase.Train when _booth.Find.IsShown => Shot.Bag,
            Phase.Train when Now.Desk.Passenger == null => Shot.Desk,
            Phase.Train when View.IsPrying => Shot.Bag,
            Phase.Train when View.Page == Pages.Plate => Shot.Plate,
            Phase.Train when View.Page == Pages.Bag => Shot.Bag,
            _ => Shot.Desk,
        };

        private void FrameBooth(bool atOnce)
        {
            Shot shot = ShotNow();
            Rect open = _screen.OpenPart();
            if (open == _framedFor && shot == _framedShot && _shape.Aspect == _framedAspect && !atOnce)
            {
                return;
            }

            // Another screen shape jumps. A page that folds away only shows more of the same picture.
            bool jump = atOnce || Options.ReducedMotion || _shape.Aspect != _framedAspect;
            _framedAspect = _shape.Aspect;
            _framedFor = open;
            _framedShot = shot;

            // On these two the room goes on behind the papers. On the others the panels hide it, and it is not drawn.
            bool drawsAll = _shape.Layout == ScreenLayout.Inner || _shape.Layout == ScreenLayout.Mac;
            _screen.CoverAround(drawsAll ? (Rect?)null : open);
            _camera.Aim(Places.FrameOf(shot, _shape.Layout), open, _shape.Aspect, drawsAll, jump);
            _focus.Set(_camera.DistanceTo(Places.Window), shot == Shot.Plate);
        }

        private Ray RayThrough(Vector2 panel)
        {
            Rect all = document.rootVisualElement.worldBound;
            return _camera.RayThrough(new Vector2(panel.x / all.width, 1f - (panel.y / all.height)));
        }

        internal void TapStage(Ray ray)
        {
            if (EndShow())
            {
                return;
            }

            if (Now.Phase == Phase.Board)
            {
                if (_booth.Board.TryTap(ray, out int cell))
                {
                    BoardPhase.TapCell(this, cell);
                }
                else if (Now.Board.Stage == BoardStage.Pinning && _booth.IsLeverAt(ray))
                {
                    Do(new PullLever());
                }

                return;
            }

            if (Now.Phase != Phase.Train || Now.Desk.Passenger == null)
            {
                return;
            }

            Touched touched = _booth.WhatIsAt(ray);
            if (View.IsPrying)
            {
                if (touched.Kind == TouchedKind.Bag)
                {
                    Do(touched.Cut!);
                }

                return;
            }

            switch (touched.Kind)
            {
                case TouchedKind.Bag when touched.Item is { } item:
                    Change(view =>
                    {
                        view.Page = Pages.Bag;
                        view.Toggle(item.Fact.Ref);
                    });
                    break;
                case TouchedKind.Bag:
                    Turn(Pages.Bag);
                    break;
                case TouchedKind.Paper:
                    Turn(Pages.OfPaper(touched.Document));
                    break;
                case TouchedKind.Stamp:
                    DeskPhase.Press(this, touched.Stamp);
                    break;
                case TouchedKind.Scale:
                    Turn(Pages.Scale);
                    break;
                case TouchedKind.Cabinet when Now.Desk.Passenger.Plate != null:
                    Turn(Pages.Plate);
                    break;
                case TouchedKind.Face:
                    Turn(Pages.Face);
                    break;
            }
        }

        private void Turn(string page) => Change(view =>
        {
            view.Page = page;
            view.IsFolded = false;
        });

        private void ReadKeys()
        {
            Keyboard? keys = Keyboard.current;
            if (keys == null || !keys.anyKey.wasPressedThisFrame || _screen.IsCovered || EndShow())
            {
                return;
            }

            if (Now.Phase == Phase.Train && Now.Desk.Passenger != null)
            {
                Key[] stampKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
                for (int i = 0; i < stampKeys.Length; i++)
                {
                    if (keys[stampKeys[i]].wasPressedThisFrame)
                    {
                        DeskPhase.Press(this, DeskPhase.Stamps[i]);
                    }
                }

                if (keys.qKey.wasPressedThisFrame)
                {
                    Do(new Weigh());
                }
                else if (keys.wKey.wasPressedThisFrame)
                {
                    Do(new OpenBag());
                }
                else if (keys.eKey.wasPressedThisFrame)
                {
                    Do(new TakeXRay());
                }
                else if (keys.rKey.wasPressedThisFrame)
                {
                    DeskPhase.PickUpPryBar(this);
                }
            }

            if (keys.tabKey.wasPressedThisFrame)
            {
                Turn(Now.Phase == Phase.Board ? Pages.Patterns : Pages.Rules);
            }

            if (keys.spaceKey.wasPressedThisFrame && Now.Phase == Phase.Board && Now.Board.Stage == BoardStage.Pinning)
            {
                Do(new PullLever());
            }
        }
    }
}
