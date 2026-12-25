#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Halt.Debugging;
using HaltNine.Booth;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Debugging
{
    /// <summary>
    /// The flat part of the debug menu, in the look of the other panels. Its few styles of its own are here
    /// and not in Booth.uss, because that file is in every build.
    /// </summary>
    internal sealed class DebugPanel
    {
        private const string ConsoleTab = "Console";

        private static readonly Color Night = new Color32(20, 27, 36, 245);
        private static readonly Color Shade = new Color32(20, 27, 36, 90);
        private static readonly Color Paper = new Color32(219, 210, 186, 255);
        private static readonly Color Ink = new Color32(27, 36, 48, 255);
        private static readonly Color Brass = new Color32(150, 112, 44, 255);

        private readonly IReadOnlyList<DebugTab> _tabs;
        private readonly Func<string, DebugReply> _run;
        private readonly Action _close;
        private readonly VisualElement _all = Make.Box("debug");
        private readonly VisualElement _panel = Make.Box("debug-panel");
        private readonly VisualElement _tabRow = Make.Box("tabs");
        private readonly VisualElement _typing = Make.Box("debug-typing");
        private readonly ScrollView _buttons = Make.Scroll("debug-buttons");
        private readonly ScrollView _answer = Make.Scroll("debug-answer");
        private readonly Label _answerText = Make.Text("", "body", "typed");
        private readonly TextField _line = new TextField();
        private readonly List<string> _typed = new List<string>();
        private string _tab;
        private int _typedAt;
        private ScreenShape _shape;

        public DebugPanel(IReadOnlyList<DebugTab> tabs, Func<string, DebugReply> run, Action close)
        {
            _tabs = tabs;
            _run = run;
            _close = close;
            _tab = tabs[0].Title;

            Fill(_all);
            _all.style.backgroundColor = Shade;
            _all.style.display = DisplayStyle.None;
            _panel.style.position = Position.Absolute;
            _panel.style.backgroundColor = Night;
            _tabRow.style.flexWrap = Wrap.Wrap;
            _buttons.style.flexGrow = 1f;
            _buttons.style.flexBasis = 0f;
            _buttons.style.marginLeft = 8f;
            _buttons.style.marginRight = 8f;
            _answer.style.flexGrow = 0f;
            _answer.style.marginLeft = 8f;
            _answer.style.marginRight = 8f;
            _answer.style.marginBottom = 6f;
            _answer.Add(Make.Box("sheet").Holding(_answerText));

            _typing.style.flexDirection = FlexDirection.Row;
            _typing.style.flexShrink = 0f;
            _typing.style.paddingLeft = 8f;
            _typing.style.paddingRight = 8f;
            DressLine();
            _typing.Holding(_line, Make.Button("Run", RunTyped, "main"));

            // A tap beside the panel closes it, so that the booth is one tap away.
            _all.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == _all)
                {
                    e.StopPropagation();
                }
            });
            _all.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target == _all)
                {
                    _close();
                }
            });
            _all.Holding(_panel.Holding(_tabRow, _typing, _buttons, _answer));
        }

        public VisualElement Element => _all;

        public bool IsOpen { get; private set; }

        public string AnswerText => _answerText.text;

        public void Open(ScreenShape shape, bool atConsole)
        {
            IsOpen = true;
            _all.style.display = DisplayStyle.Flex;
            _all.BringToFront();
            if (atConsole)
            {
                _tab = ConsoleTab;
            }

            Arrange(shape);
            Draw();
        }

        public void Close()
        {
            IsOpen = false;
            _line.Blur();
            _all.style.display = DisplayStyle.None;
        }

        /// <summary>Keeps to the right place when the phone is folded while the menu is open.</summary>
        public void Follow(ScreenShape shape)
        {
            if (IsOpen && !shape.SameAs(_shape))
            {
                Arrange(shape);
            }
        }

        public void ShowTab(string title)
        {
            _tab = title;
            Arrange(_shape);
            Draw();
        }

        public void Press(string line)
        {
            DebugReply reply = _run(line);
            _answerText.text = "> " + line + "\n" + reply.Text;
            _answer.scrollOffset = Vector2.zero;
        }

        private static void Fill(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;
        }

        private static void Frame(IStyle style, Color colour, float width, float radius)
        {
            style.borderLeftColor = colour;
            style.borderRightColor = colour;
            style.borderTopColor = colour;
            style.borderBottomColor = colour;
            style.borderLeftWidth = width;
            style.borderRightWidth = width;
            style.borderTopWidth = width;
            style.borderBottomWidth = width;
            style.borderTopLeftRadius = radius;
            style.borderTopRightRadius = radius;
            style.borderBottomLeftRadius = radius;
            style.borderBottomRightRadius = radius;
        }

        /// <summary>
        /// Small screens show the menu below and the booth above it. Others show it on the right. For typing it
        /// goes up to the top, because the keyboard of the phone covers the lower half.
        /// </summary>
        private void Arrange(ScreenShape shape)
        {
            _shape = shape;
            bool isTall = shape.Layout == ScreenLayout.Cover;
            bool isTyping = _tab == ConsoleTab;
            _panel.style.left = Length.Percent(isTall ? 0f : 50f);
            _panel.style.top = Length.Percent(isTall && !isTyping ? 34f : 0f);
            _panel.style.right = 0f;
            _panel.style.bottom = 0f;
            _panel.style.paddingLeft = isTall ? shape.Safe.xMin / shape.Scale : 0f;
            _panel.style.paddingRight = (shape.Width - shape.Safe.xMax) / shape.Scale;
            _panel.style.paddingTop = isTall && !isTyping ? 0f : (shape.Height - shape.Safe.yMax) / shape.Scale;
            _panel.style.paddingBottom = shape.Safe.yMin / shape.Scale;
        }

        private void Draw()
        {
            _tabRow.Clear();
            foreach (string title in _tabs.Select(tab => tab.Title).Append(ConsoleTab))
            {
                _tabRow.Add(Make.Tap(() => ShowTab(title), "tab").When(title == _tab, "tab-open").Grained(title == _tab ? Grain.Paper : Grain.Wood)
                    .Holding(Make.Text(title, "tab-text")));
            }

            _tabRow.Add(Make.Tap(_close, "tab", "tab-fixed").Grained(Grain.Wood).Holding(Make.Text("Close", "tab-text")));

            bool isTyping = _tab == ConsoleTab;
            _typing.style.display = isTyping ? DisplayStyle.Flex : DisplayStyle.None;
            _buttons.style.display = isTyping ? DisplayStyle.None : DisplayStyle.Flex;
            _answer.style.flexGrow = isTyping ? 1f : 0f;
            _answer.style.flexBasis = isTyping ? new StyleLength(0f) : Length.Percent(26f);
            _buttons.Clear();
            if (isTyping)
            {
                _line.schedule.Execute(() => _line.Focus());
                return;
            }

            _buttons.scrollOffset = Vector2.zero;
            foreach (DebugGroup group in _tabs.First(tab => tab.Title == _tab).Groups)
            {
                VisualElement row = Make.Box("row");
                foreach (DebugButton button in group.Buttons)
                {
                    row.Add(Make.Button(button.Label, () => Press(button.Line), "small-button"));
                }

                _buttons.Holding(Make.Text(group.Title, "chapter"), row);
            }
        }

        /// <summary>Takes every bit of Unity's own look off the text field.</summary>
        private void DressLine()
        {
            _line.style.flexGrow = 1f;
            _line.style.flexShrink = 1f;
            _line.style.flexBasis = 0f;
            _line.style.marginLeft = 0f;
            _line.style.marginRight = 6f;
            _line.style.marginTop = 3f;
            _line.style.marginBottom = 3f;
            _line.AddToClassList("typed");
            VisualElement paper = _line.Q(className: TextField.inputUssClassName);
            paper.style.backgroundColor = Paper;
            paper.style.color = Ink;
            paper.style.minHeight = 56f;
            paper.style.paddingLeft = 12f;
            paper.style.paddingRight = 12f;
            Frame(paper.style, Brass, 1f, 5f);
            paper.Grained(Grain.Paper);
            _line.textSelection.cursorColor = Ink;
            _line.textSelection.selectionColor = new Color32(242, 184, 75, 140);

            // The phone would else put a white box of its own over the keyboard.
            _line.hideMobileInput = true;
            _line.autoCorrection = false;
            _line.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _line.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
        }

        private void OnKey(KeyDownEvent e)
        {
            switch (e.keyCode)
            {
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    RunTyped();
                    break;
                case KeyCode.UpArrow:
                    Recall(-1);
                    break;
                case KeyCode.DownArrow:
                    Recall(1);
                    break;
                default:
                    if (e.character != '\n' && e.character != '`')
                    {
                        return;
                    }

                    break;
            }

            e.StopImmediatePropagation();
            _line.focusController.IgnoreEvent(e);
        }

        private void RunTyped()
        {
            string line = _line.value.Trim();
            _line.value = "";
            if (line.Length > 0)
            {
                _typed.Remove(line);
                _typed.Add(line);
                _typedAt = _typed.Count;
                Press(line);
            }

            _line.schedule.Execute(() => _line.Focus());
        }

        /// <summary>Goes through what was typed before.</summary>
        private void Recall(int step)
        {
            _typedAt = Mathf.Clamp(_typedAt + step, 0, _typed.Count);
            _line.value = _typedAt < _typed.Count ? _typed[_typedAt] : "";
            _line.cursorIndex = _line.value.Length;
            _line.selectIndex = _line.value.Length;
        }
    }
}
