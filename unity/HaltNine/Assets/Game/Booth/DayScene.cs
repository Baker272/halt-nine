#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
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
    public sealed class DayScene : MonoBehaviour, IDesk
    {
        private const float TapSlack = 14f;

        [SerializeField] private BoothLook look = null!;
        [SerializeField] private Camera boothCamera = null!;
        [SerializeField] private UIDocument document = null!;

        private Shelf _shelf = null!;
        private RunKeeper _run = null!;
        private BoothSet _booth = null!;
        private BoothCamera _camera = null!;
        private BoothScreen _screen = null!;
        private ScreenShape _shape;
        private ScreenShape? _fixedShape;
        private Rect _framedFor;
        private Shot _framedShot;
        private float _framedAspect;
        private PlayLog _log = null!;
        private Vector2? _pressedAt;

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

        internal Camera Camera => boothCamera;

        internal RunKeeper Run => _run;

        private static ulong NewSeed => BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);

        void IDesk.Do(Command command) => Do(command);

        void IDesk.Change(Action<ViewState> change) => Change(change);

        void IDesk.LookThrough(int slice)
        {
            View.Slice = slice;
            DrawBooth(atOnce: false);
        }

        void IDesk.Explain(string text) => _screen.Say(text);

        void IDesk.StartAgain()
        {
            _run.StartAgain(NewSeed);
            View = ViewState.From(null, Now);
            _screen.ForgetPlaces();
            Draw(atOnce: false);
        }

        internal CommandResult Do(Command command)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            CommandResult result = _run.Do(command);
            if (!result.Accepted)
            {
                _screen.Say(Words.Game.Refusal(result.Rejection));
                return result;
            }

            foreach (GameEvent happened in result.Events)
            {
                Follow(happened);
            }

            Draw(atOnce: Options.ReducedMotion);
            _log.Note(command.GetType().Name + " to new picture", watch);
            SaveView();
            return result;
        }

        internal void Change(Action<ViewState> change)
        {
            change(View);
            Draw(atOnce: Options.ReducedMotion);
            SaveView();
        }

        /// <summary>Tests give the screen a size this computer does not have.</summary>
        internal void Pretend(ScreenShape? shape)
        {
            _fixedShape = shape;
            FitScreen();
        }

        internal void FinishMotion()
        {
            _booth.Finish();
            _camera.Finish();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            _shelf = new Shelf(LoadedContent.Load(), look);
            Words = new Words(_shelf.Content);
            gameObject.AddComponent<StepLoop>();
            _run = new RunKeeper(
                Rules, StorageForTests ?? new DiskSaveStorage(Path.Combine(Application.persistentDataPath, "saves")), SeedForTests ?? NewSeed);
            View = ViewState.From(_run.ViewData, Now);
            _log = new PlayLog(Application.persistentDataPath);
            _booth = BoothSet.Create(_shelf, transform);
            _camera = new BoothCamera(boothCamera);
        }

        private void Start()
        {
            _screen = new BoothScreen(document.rootVisualElement, this);
            _screen.Stage.RegisterCallback<PointerDownEvent>(e => _pressedAt = e.position);
            _screen.Stage.RegisterCallback<PointerUpEvent>(e =>
            {
                if (_pressedAt is { } from && Vector2.Distance(from, e.position) < TapSlack)
                {
                    TapStage(RayThrough(e.position));
                }

                _pressedAt = null;
            });
            FitScreen();
            Draw(atOnce: true);
        }

        private void Update()
        {
            FitScreen();
            _log.Tick(_shape);
            _camera.Tick(Time.deltaTime);
            FrameBooth(atOnce: false);
            ReadKeys();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                _log.Write();
                SaveView();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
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
                    _booth.ThrowLever();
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
            if (_run != null && View != null)
            {
                _run.SaveView(View.ToBytes());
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
            DrawBooth(atOnce);
        }

        private void DrawBooth(bool atOnce)
        {
            _booth.Person.ReducedMotion = Options.ReducedMotion;
            PassengerView? person = Now.Desk.Passenger;
            _booth.Show(person, View.Stamp, View.Slice, atOnce);
            _booth.Board.Show(Now.Board, CellsThatScore(), atOnce);
            FrameBooth(atOnce);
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
            Phase.Board => Shot.Board,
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

            // When the hole itself changes, the picture jumps along with the panels around it.
            bool jump = atOnce || open != _framedFor || _shape.Aspect != _framedAspect;
            _framedAspect = _shape.Aspect;
            _framedFor = open;
            _framedShot = shot;
            bool isWide = _shape.Layout == ScreenLayout.Mac || _shape.Layout == ScreenLayout.HalfOpen;
            (Bounds box, float pitch) = BoothSet.FrameOf(shot, isWide);
            _camera.Aim(box, pitch, open, _shape.Aspect, jump);
        }

        private Ray RayThrough(Vector2 panel)
        {
            Rect all = document.rootVisualElement.worldBound;
            return boothCamera.ViewportPointToRay(new Vector3(panel.x / all.width, 1f - (panel.y / all.height), 0f));
        }

        internal void TapStage(Ray ray)
        {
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

            if (_booth.Bag.TryTap(ray, out Cut cut, out BagItemView? item))
            {
                if (View.IsPrying)
                {
                    Do(cut);
                }
                else if (item != null)
                {
                    Change(view =>
                    {
                        view.Page = Pages.Bag;
                        view.Toggle(item.Fact.Ref);
                    });
                }
                else
                {
                    Turn(Pages.Bag);
                }
            }
            else if (_booth.TryTapStamp(ray, out Verdict verdict))
            {
                DeskPhase.Press(this, verdict);
            }
            else if (_booth.IsScaleAt(ray))
            {
                Turn(Pages.Scale);
            }
            else if (Now.Desk.Passenger.Plate != null && _booth.IsCabinetAt(ray))
            {
                Turn(Pages.Plate);
            }
            else if (_booth.Person.IsFaceAt(ray))
            {
                Turn(Pages.Face);
            }
        }

        private void Turn(string page) => Change(view => view.Page = page);

        private void ReadKeys()
        {
            Keyboard? keys = Keyboard.current;
            if (keys == null || !keys.anyKey.wasPressedThisFrame || View.ResultsSeen < Now.Desk.Results.Count)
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
