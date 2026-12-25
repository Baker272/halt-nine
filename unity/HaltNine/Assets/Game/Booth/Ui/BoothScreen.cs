#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Halt.Content;
using Halt.Core;
using Halt.Core.Desk;
using Halt.Core.Flow;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// Everything flat on the screen. It is built again from the Observation and the view after every
    /// change, and arranged for the shape of the screen. The stage is the hole the booth shows through.
    /// </summary>
    internal sealed class BoothScreen
    {
        private const long ToastMilliseconds = 2600;

        private static readonly string[] LayoutClasses = { "layout-cover", "layout-inner", "layout-half", "layout-mac" };

        private readonly IDesk _desk;
        private readonly VisualElement _root;
        private readonly VisualElement[] _around = { Make.Box("around"), Make.Box("around"), Make.Box("around"), Make.Box("around") };
        private readonly VisualElement _frame = Make.Box("frame");
        private readonly VisualElement _top = Make.Box("top");
        private readonly VisualElement _case = Make.Box("case-panel");
        private readonly VisualElement _dock = Make.Box("dock");
        private readonly VisualElement _bottom = Make.Box("bottom");
        private readonly VisualElement _strip = Make.Box("strip");
        private readonly VisualElement _count = Make.Box("count");
        private readonly Label _countLine = Make.Text("", "count-line");
        private readonly Label _countTotal = Make.Text("", "count-total");
        private readonly Label _toast = Make.Text("", "toast");
        private readonly Dictionary<string, Vector2> _scrolled = new Dictionary<string, Vector2>();
        private ScreenShape _shape;
        private float _tabsOffset;
        private string _openPage = "";
        private bool _optionsOpen;
        private bool _sureToStartOver;

        /// <param name="tapped">Hears of everything flat that is tapped.</param>
        public BoothScreen(VisualElement root, IDesk desk, Action<VisualElement> tapped)
        {
            _root = root;
            _desk = desk;
            _root.AddToClassList("screen");
            _root.pickingMode = PickingMode.Ignore;
            _root.RegisterCallback<ClickEvent>(
                click =>
                {
                    for (var what = click.target as VisualElement; what != null; what = what.parent)
                    {
                        if (what.ClassListContains("tap"))
                        {
                            tapped(what);
                            return;
                        }
                    }
                },
                TrickleDown.TrickleDown);
            _frame.pickingMode = PickingMode.Ignore;
            foreach (VisualElement side in _around)
            {
                side.pickingMode = PickingMode.Ignore;
            }

            _toast.pickingMode = PickingMode.Ignore;
            _count.pickingMode = PickingMode.Ignore;
            _root.Holding(_around).Holding(_frame, _count.Holding(_countLine, _countTotal), _toast);
        }

        /// <summary>A result or the options lie open, and the booth has to wait.</summary>
        public bool IsCovered => IsHeldBack || _optionsOpen || _desk.View.ResultsSeen < _desk.Now.Desk.Results.Count;

        /// <summary>Something from outside lies over the whole screen and takes all taps and keys.</summary>
        public bool IsHeldBack { get; set; }

        private bool HasNews => !_optionsOpen && _desk.View.ResultsSeen < _desk.Now.Desk.Results.Count;

        /// <summary>
        /// On a closed phone the page gives its room to the booth when the player folds it, and by itself
        /// while a stamp or the pry bar is in hand, because then nobody reads.
        /// </summary>
        private bool IsFolded => _shape.Layout == ScreenLayout.Cover && !_optionsOpen && !HasNews && _desk.Now.Phase == Phase.Train &&
            _desk.Now.Desk.Passenger != null && (_desk.View.IsFolded || _desk.View.IsPrying || _desk.View.Stamp != null);

        /// <summary>The part of the screen that shows the booth. It takes the taps on the scene.</summary>
        public VisualElement Stage { get; } = Make.Box("stage");

        public void Arrange(ScreenShape shape)
        {
            _shape = shape;
            foreach (string name in LayoutClasses)
            {
                _root.RemoveFromClassList(name);
            }

            _root.AddToClassList(LayoutClasses[(int)shape.Layout]);
            SetTextSize();
            _frame.style.paddingLeft = shape.Safe.xMin / shape.Scale;
            _frame.style.paddingRight = (shape.Width - shape.Safe.xMax) / shape.Scale;
            _frame.style.paddingTop = (shape.Height - shape.Safe.yMax) / shape.Scale;
            _frame.style.paddingBottom = shape.Safe.yMin / shape.Scale;
            _frame.Clear();
            switch (shape.Layout)
            {
                case ScreenLayout.Cover:
                    _frame.Holding(_top, Stage, _case, _bottom);
                    break;
                case ScreenLayout.Inner:
                    _frame.Holding(Make.Box("column", "half").Holding(_top, Stage, _bottom), Make.Box("column", "half", "right").Holding(_case, _dock));
                    break;
                case ScreenLayout.HalfOpen:
                    _frame.Holding(
                        Make.Box("upper").Holding(_top, Stage),
                        Make.Box("lower").Holding(Make.Box("column", "half").Holding(_case, _strip), Make.Box("column", "half", "right").Holding(_dock, _bottom)));
                    break;
                default:
                    _frame.Holding(Make.Box("column", "side").Holding(_case), Make.Box("column", "grow").Holding(_top, Stage, _bottom), Make.Box("column", "side").Holding(_dock));
                    break;
            }
        }

        public void Draw()
        {
            PhaseContent content = BuildPhase();
            Remember(_case);
            Remember(_dock);
            DrawTop();
            DrawTally();
            _case.EnableInClassList("folded", IsFolded);
            _case.EnableInClassList("fits", _shape.Layout == ScreenLayout.Cover && !_optionsOpen && !Options.HasBigText &&
                (HasNews || (_desk.Now.Phase == Phase.Train && (_desk.Now.Desk.Passenger == null || _desk.View.Page is Pages.Bag or Pages.Scale or Pages.Plate))));
            DrawPages(content);
            _bottom.Clear();
            _strip.Clear();
            if (HasNews)
            {
                _bottom.Add(Make.Box("controls").Holding(Make.Button(_desk.Words.Ui("go_on"), () => _desk.Change(view => view.ResultsSeen++), "main")));
                return;
            }

            // On a table the flat half is low, so what is in hand lies under the papers and not over the stamps.
            VisualElement strip = _shape.Layout == ScreenLayout.HalfOpen ? _strip : _bottom;
            if (content.Claims != null && !Options.HasBigText)
            {
                strip.Add(content.Claims);
            }

            if (content.Strip != null)
            {
                strip.Add(content.Strip);
            }

            _bottom.Add(content.Controls);
        }

        /// <summary>One line of the count-up over the booth. Null takes it away.</summary>
        public void ShowCount(string? line, string total)
        {
            _count.EnableInClassList("count-on", line != null);
            _countLine.text = line ?? "";
            _countTotal.text = total;
        }

        public void Say(string text)
        {
            _toast.text = text;
            _toast.AddToClassList("toast-on");
            _toast.schedule.Execute(() =>
            {
                if (_toast.text == text)
                {
                    _toast.RemoveFromClassList("toast-on");
                }
            }).StartingIn(ToastMilliseconds);
        }

        /// <summary>The open part of the screen from 0 to 1, with the origin at the lower left.</summary>
        public Rect OpenPart()
        {
            Rect stage = Stage.worldBound;
            Rect all = _root.worldBound;
            if (!(stage.width > 1f) || !(stage.height > 1f) || !(all.width > 1f))
            {
                return new Rect(0f, 0f, 1f, 1f);
            }

            return Rect.MinMaxRect(
                (stage.xMin - all.xMin) / all.width,
                1f - ((stage.yMax - all.yMin) / all.height),
                (stage.xMax - all.xMin) / all.width,
                1f - ((stage.yMin - all.yMin) / all.height));
        }

        /// <summary>
        /// Paints everything but the hole, because the camera draws nothing there and what the last picture
        /// left behind would shine through.
        /// </summary>
        /// <param name="open">The hole as <see cref="OpenPart"/> gives it, or null when the camera draws the whole screen.</param>
        public void CoverAround(Rect? open)
        {
            // In parts of the screen, so that it still fits when only the scale of the panel changes.
            Rect hole = open ?? new Rect(0f, 0f, 1f, 1f);
            Place(_around[0], 0f, 0f, 1f, 1f - hole.yMax);
            Place(_around[1], 0f, 1f - hole.yMin, 1f, 1f);
            Place(_around[2], 0f, 0f, hole.xMin, 1f);
            Place(_around[3], hole.xMax, 0f, 1f, 1f);
        }

        private static void Place(VisualElement side, float left, float top, float right, float bottom)
        {
            side.style.left = Length.Percent(left * 100f);
            side.style.top = Length.Percent(top * 100f);
            side.style.width = Length.Percent((right - left) * 100f);
            side.style.height = Length.Percent((bottom - top) * 100f);
        }

        /// <summary>A tap on the open page folds it away. Any tab brings a page back.</summary>
        internal void TapTab(string page)
        {
            bool wasFolded = IsFolded;
            bool isOpen = page == _openPage;
            _desk.Change(view =>
            {
                view.Page = page;
                view.IsFolded = isOpen && !wasFolded && _shape.Layout == ScreenLayout.Cover;
                if (wasFolded)
                {
                    view.Stamp = null;
                    view.IsPrying = false;
                }
            });
        }

        internal void ShowOptions(bool open)
        {
            _optionsOpen = open;
            _sureToStartOver = false;
            Draw();
        }

        private void OptionsChanged()
        {
            SetTextSize();
            _desk.Change(_ => { });
        }

        private void StartOver()
        {
            if (_sureToStartOver)
            {
                _optionsOpen = false;
                _sureToStartOver = false;
                _desk.StartAgain();
                return;
            }

            _sureToStartOver = true;
            Draw();
        }

        private void SetTextSize()
        {
            foreach (int size in Options.TextSizes)
            {
                _root.EnableInClassList("text-" + size, Options.TextSize == size);
            }
        }

        private PhaseContent BuildPhase() => _desk.Now.Phase switch
        {
            Phase.Dawn => DawnPhase.Build(_desk),
            Phase.Train => DeskPhase.Build(_desk),
            Phase.Board => BoardPhase.Build(_desk),
            _ => EveningPhase.Build(_desk),
        };

        private void DrawTop()
        {
            Observation now = _desk.Now;
            Words words = _desk.Words;
            _top.Clear();
            _top.Add(Make.Tap(() => ShowOptions(!_optionsOpen), "top-options").Holding(
                Make.Text(words.Ui("day", ("day", now.Day)), "top-day"), Make.Text(words.Ui("options"), "counter-label")));
            if (now.Phase == Phase.Train)
            {
                AddPressure(now.Desk.Pressure);
                _top.Add(Counter(words.Ui("train"), words.Ui("part", ("number", now.Desk.PassengersCalled), ("all", now.Desk.PassengersOnTrain))));
            }
            else
            {
                if (now.Phase == Phase.Board && now.Board.ReflipPrice > 0)
                {
                    AddPressure(now.Board.Pressure);
                }

                _top.Add(Counter(words.Ui("duty.made"), Words.Number(now.Board.Total.Value)));
                _top.Add(Counter(words.Game.NameOf(GameWord.Duty), Words.Number(now.Board.Duty)));
            }
        }

        /// <summary>The slate by the window in small, because the camera does not always see it.</summary>
        private void DrawTally()
        {
            Stage.Clear();
            if (_desk.Now.Phase != Phase.Train || _desk.Now.Desk.Tally is not { } tally)
            {
                return;
            }

            VisualElement card = Make.Box("tally");
            card.pickingMode = PickingMode.Ignore;
            foreach (TallyRow row in tally.Rows)
            {
                card.Add(Mark(Signs.Of(row.Suit), row.Left));
            }

            if (tally.HasUncounted)
            {
                card.Add(Mark(Signs.Late, tally.IsUncountedLeft ? 1 : 0));
            }

            Stage.Add(card);
        }

        private static VisualElement Mark(Texture2D sign, int left)
        {
            VisualElement kind = Make.Box("tally-row").When(left == 0, "tally-done");
            kind.pickingMode = PickingMode.Ignore;
            Label number = Make.Text(left.ToString(CultureInfo.InvariantCulture), "tally-left");
            number.pickingMode = PickingMode.Ignore;
            return kind.Holding(Make.Sign(sign, "tally-sign"), number);
        }

        private void AddPressure(int pressure)
        {
            if (SteamBar.Of(pressure, _desk.Now.Board.ReflipPrice) is { } bar)
            {
                _top.Add(bar);
            }

            _top.Add(Counter(_desk.Words.Game.NameOf(GameWord.Pressure), pressure.ToString(CultureInfo.InvariantCulture)));
        }

        private static VisualElement Counter(string label, string value) =>
            Make.Box("counter").Holding(Make.Text(label, "counter-label"), Make.Text(value, "counter-value"));

        private void DrawPages(PhaseContent content)
        {
            _case.Clear();
            _dock.Clear();
            if (_optionsOpen)
            {
                _case.Add(Scroll("options", OptionsPage.Build(_desk, _sureToStartOver, OptionsChanged, StartOver, () => ShowOptions(false))));
                DrawDock(content);
                return;
            }

            if (_desk.View.ResultsSeen < _desk.Now.Desk.Results.Count)
            {
                string news = "news" + _desk.View.ResultsSeen;
                _case.Add(Scroll(news, EveningPhase.CaseCard(_desk, _desk.Now.Desk.Results[_desk.View.ResultsSeen], withReaction: true)));
                DrawDock(content);
                return;
            }

            var pages = new List<Page>(content.Pages);
            if (_shape.Layout == ScreenLayout.Cover && content.Docked != null)
            {
                pages.Add(content.Docked);
            }

            Page open = pages.FirstOrDefault(p => p.Id == _desk.View.Page) ?? pages[0];
            _openPage = open.Id;
            bool isFolded = IsFolded;
            if (pages.Count > 1)
            {
                // One row that slides. The rulebook keeps its place at the right end.
                var sliding = new ScrollView(ScrollViewMode.Horizontal)
                {
                    horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                    verticalScrollerVisibility = ScrollerVisibility.Hidden,
                };
                sliding.AddToClassList("tabs-sliding");
                TabStrip.Follow(sliding, out VisualElement edges);
                VisualElement tabs = Make.Box("tabs").Holding(Make.Box("tabs-window").Holding(sliding, edges));
                VisualElement? openTab = null;
                foreach (Page page in pages)
                {
                    VisualElement tab = Make.Tap(() => TapTab(page.Id), "tab").When(page == open && !isFolded, "tab-open").Grained(page == open && !isFolded ? Grain.Paper : Grain.Wood);
                    if (page.Sign != null)
                    {
                        tab.Add(Make.Sign(page.Sign, "tab-sign"));
                    }

                    tab.Add(Make.Text(page.Title, "tab-text"));
                    tab.When(page == content.Docked, "tab-fixed");
                    (page == content.Docked ? tabs : sliding).Add(tab);
                    if (page == open && page != content.Docked)
                    {
                        openTab = tab;
                    }
                }

                sliding.scrollOffset = new Vector2(_tabsOffset, 0f);
                sliding.contentContainer.RegisterCallback<GeometryChangedEvent>(_ =>
                {
                    // A second drawing in the same frame has already thrown this row away.
                    if (sliding.panel == null)
                    {
                        return;
                    }

                    sliding.scrollOffset = new Vector2(_tabsOffset, 0f);
                    if (openTab != null)
                    {
                        TabStrip.SlideTo(sliding, openTab);
                        openTab = null;
                    }
                });
                sliding.horizontalScroller.valueChanged += offset => _tabsOffset = offset;
                _case.Add(tabs);
            }

            if (isFolded)
            {
                DrawDock(content);
                return;
            }

            VisualElement built = open.Build();
            if (_desk.Words.Game.HintFor(_desk.Now) is { } hint)
            {
                // Only in a first run. It follows from what is on the desk, so nobody has to remember it.
                VisualElement card = Make.Box("hint-card");
                foreach (TextLine line in hint.Lines)
                {
                    card.Add(Make.Text(line.ToString(), "body"));
                }

                built = Make.Box().Holding(card, built);
            }

            if (content.Claims != null && Options.HasBigText)
            {
                built = Make.Box().Holding(content.Claims, built);
            }

            _case.Add(Scroll(open.Id, built));
            DrawDock(content);
        }

        private void DrawDock(PhaseContent content)
        {
            if (_shape.Layout != ScreenLayout.Cover && content.Docked != null)
            {
                _dock.Add(Scroll(content.Docked.Id, content.Docked.Build()));
            }
        }

        /// <summary>Pages open where the player left them.</summary>
        private ScrollView Scroll(string id, VisualElement page)
        {
            ScrollView scroll = Make.Scroll("page");
            scroll.name = id;
            scroll.Add(page);
            if (_scrolled.TryGetValue(id, out Vector2 at))
            {
                scroll.scrollOffset = at;
                scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(Restore);
            }

            return scroll;

            void Restore(GeometryChangedEvent e)
            {
                scroll.contentContainer.UnregisterCallback<GeometryChangedEvent>(Restore);
                scroll.scrollOffset = at;
            }
        }

        private void Remember(VisualElement panel)
        {
            if (panel.Q<ScrollView>(className: "page") is { } scroll)
            {
                _scrolled[scroll.name] = scroll.scrollOffset;
            }
        }

        public void ForgetPlaces() => _scrolled.Clear();
    }
}
