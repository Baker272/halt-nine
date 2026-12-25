#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Halt.Debugging;
using HaltNine.Booth;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace HaltNine.Debugging
{
    /// <summary>
    /// The debug menu of test builds. Three fingers held on the screen open it, and on a keyboard F1 or the
    /// key left of the 1. This whole assembly is missing in a build without HALT_DEBUG.
    /// A Mac build also takes lines at its start: -halt-debug "jump 3 board; win".
    /// </summary>
    internal sealed class DebugTools : MonoBehaviour
    {
        private const int LongestLog = 6000;

        private readonly ThreeFingers _fingers = new ThreeFingers();
        private readonly FrameRate _rate = new FrameRate();
        private Label _tag = null!;
        private DayScene _day = null!;
        private DayTarget _target = null!;
        private bool _showsRate;
        private bool _wasArmed;

        public static DebugTools? Current { get; private set; }

        public DebugConsole Console { get; private set; } = null!;

        /// <summary>Null until the scene has drawn its own screen.</summary>
        public DebugPanel? Panel { get; private set; }

        public string TagText => _tag.text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Begin()
        {
            SceneManager.sceneLoaded -= AddTo;
            SceneManager.sceneLoaded += AddTo;
        }

        private static void AddTo(Scene scene, LoadSceneMode mode)
        {
            DayScene? day = FindAnyObjectByType<DayScene>();
            if (day != null && day.Run != null && day.GetComponent<DebugTools>() == null)
            {
                day.gameObject.AddComponent<DebugTools>();
            }
        }

        /// <summary>Runs a line as if somebody had typed it, and draws what changed.</summary>
        public DebugReply Run(string line)
        {
            _day.EndShowForDebugging();
            DebugReply reply = Console.Run(line);
            _target.ShowChanges();
            DrawTag();
            return reply;
        }

        public void Open(bool atConsole)
        {
            _day.Screen.IsHeldBack = true;
            Panel!.Open(_day.Shape, atConsole);
        }

        public void Close()
        {
            Panel!.Close();
            _day.Screen.IsHeldBack = false;
        }

        private void Awake()
        {
            Current = this;
            _tag = Make.Text("", "small", "debug-tag");
            _day = GetComponent<DayScene>();
            _target = new DayTarget(_day);
            Console = new DebugConsole(_target, _day.Words.Game, _day.Rules, () => BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0));
            Console.Add(new DebugCommand("speed", "<percent>", "Slows the picture down or speeds it up, from 5 to 800.", SetSpeed));
            Console.Add(new DebugCommand("fps", "", "Shows or hides the frame rate.", _ => ToggleRate()));
            Console.Add(new DebugCommand("log", "", "Shows the end of the speed log, in builds that write one.", _ => ShowLog()));
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Update()
        {
            if (Panel == null)
            {
                if (_day.Screen == null)
                {
                    return;
                }

                Build();
            }

            ReadKeys();
            ReadFingers();
            Panel!.Follow(_day.Shape);
            PlaceTag();
            if (_rate.Tick(Time.unscaledDeltaTime) && _showsRate)
            {
                DrawTag();
            }
        }

        private void Build()
        {
            var view = new DebugTab(
                "Picture",
                new DebugGroup("Speed", new[] { 10, 25, 50, 100, 200, 400 }.Select(percent => new DebugButton(percent + "%", "speed " + percent)).ToArray()),
                new DebugGroup("Frames", new[] { new DebugButton("Frame rate", "fps"), new DebugButton("Speed log", "log") }));
            Panel = new DebugPanel(DebugMenu.Tabs(_day.Words.Game, _day.Rules).Append(view).ToArray(), Run, Close);
            _tag.pickingMode = PickingMode.Ignore;
            _tag.style.position = Position.Absolute;
            _tag.style.backgroundColor = (Color)new Color32(20, 27, 36, 235);
            _tag.style.paddingLeft = 8f;
            _tag.style.paddingRight = 8f;
            _tag.style.color = (Color)new Color32(242, 184, 75, 255);
            _day.Root.Holding(_tag, Panel.Element);
            DrawTag();
            string[] arguments = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(arguments, "-halt-debug");
            if (at >= 0 && at + 1 < arguments.Length)
            {
                Debug.Log("Debug console: " + Run(arguments[at + 1]).Text);
            }
        }

        private void ReadKeys()
        {
            Keyboard? keys = Keyboard.current;
            if (keys == null)
            {
                return;
            }

            if (keys.f1Key.wasPressedThisFrame || keys.backquoteKey.wasPressedThisFrame)
            {
                if (Panel!.IsOpen)
                {
                    Close();
                }
                else
                {
                    Open(atConsole: keys.backquoteKey.wasPressedThisFrame);
                }
            }
            else if (keys.escapeKey.wasPressedThisFrame && Panel!.IsOpen)
            {
                Close();
            }
        }

        private void ReadFingers()
        {
            bool isReady = _fingers.Tick(Time.unscaledDeltaTime, _day.Shape.Scale);
            if (_fingers.IsArmed && !_wasArmed && !Panel!.IsOpen)
            {
                LetGoOfButtons();
                _day.Screen.Say("Let go to open the test tools");
            }

            _wasArmed = _fingers.IsArmed;

            // Only now, so that the game sees every finger leave where it came down.
            if (isReady && !Panel!.IsOpen)
            {
                Open(atConsole: false);
            }
        }

        /// <summary>What lies under the three fingers must not count as pressed. The stage lets go by itself.</summary>
        private void LetGoOfButtons()
        {
            for (int pointer = 0; pointer < PointerId.maxPointers; pointer++)
            {
                if (_day.Root.panel.GetCapturingElement(pointer) is VisualElement holder && holder != _day.Screen.Stage)
                {
                    holder.ReleasePointer(pointer);
                }
            }
        }

        /// <summary>In the corner of the booth, where no panel, camera or fold is in the way.</summary>
        private void PlaceTag()
        {
            Rect stage = _day.Screen.Stage.worldBound;
            Rect all = _day.Root.worldBound;
            if (stage.width > 1f)
            {
                _tag.style.left = stage.xMin - all.xMin;
                _tag.style.top = stage.yMin - all.yMin;
            }
        }

        private void DrawTag()
        {
            string run = _target.Session.IsDebugRun ? "TEST RUN" : "";
            string rate = _showsRate ? _rate.Text : "";
            string speed = Mathf.Approximately(Time.timeScale, 1f) ? "" : Mathf.RoundToInt(Time.timeScale * 100f) + "% speed";
            _tag.text = string.Join("  ", new[] { run, speed, rate }.Where(part => part.Length > 0));
            _tag.style.display = _tag.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private DebugReply SetSpeed(IReadOnlyList<string> words)
        {
            if (words.Count != 1 || !int.TryParse(words[0].TrimEnd('%'), NumberStyles.None, CultureInfo.InvariantCulture, out int percent) || percent < 5 || percent > 800)
            {
                return DebugReply.Failed("Say a number from 5 to 800. 100 is the usual speed.");
            }

            Time.timeScale = percent / 100f;
            return DebugReply.Done("The picture runs at " + percent + "%.");
        }

        private DebugReply ToggleRate()
        {
            _showsRate = !_showsRate;
            return DebugReply.Done(_showsRate ? "The frame rate is in the corner of the booth. In the Editor it says nothing about the phone." : "The frame rate is hidden.");
        }

        private static DebugReply ShowLog()
        {
            string file = Path.Combine(Application.persistentDataPath, "play.txt");
            try
            {
                if (!File.Exists(file))
                {
                    return DebugReply.Failed("This build writes no speed log. It needs HALT_PLAY_LOG=1.");
                }

                string text = File.ReadAllText(file);
                return DebugReply.Done(text.Length > LongestLog ? text.Substring(text.Length - LongestLog) : text);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return DebugReply.Failed("The speed log cannot be read right now.");
            }
        }
    }
}
