#nullable enable
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace HaltNine.Debugging
{
    /// <summary>
    /// Three fingers that rest on the screen and then let go. No hand does that by accident, and nothing in
    /// the game needs three.
    /// </summary>
    internal sealed class ThreeFingers
    {
        private const int Fingers = 3;
        private const float HoldSeconds = 0.7f;
        private const float SlackInUnits = 24f;

        private readonly Vector2[] _from = new Vector2[Fingers];
        private readonly int[] _ids = new int[Fingers];
        private float _heldFor;
        private bool _hasStarted;

        /// <summary>They have been down for long enough, and the last one is not up yet.</summary>
        public bool IsArmed { get; private set; }

        /// <summary>True in the one frame in which the last finger lets go.</summary>
        public bool Tick(float seconds, float scale)
        {
            int down = Down(scale, out bool same);
            if (IsArmed)
            {
                IsArmed = down > 0;
                return !IsArmed;
            }

            _heldFor = down == Fingers && same ? _heldFor + seconds : 0f;
            IsArmed = _heldFor >= HoldSeconds;
            if (IsArmed)
            {
                _hasStarted = false;
                _heldFor = 0f;
            }

            return false;
        }

        /// <summary>Counts the fingers, and tells whether they are the same three in the same places.</summary>
        private int Down(float scale, out bool same)
        {
            same = false;
            int down = 0;
            bool isStill = true;
            foreach (TouchControl touch in Touchscreen.current?.touches ?? default)
            {
                if (!touch.press.isPressed)
                {
                    continue;
                }

                if (down < Fingers)
                {
                    Vector2 at = touch.position.ReadValue();
                    int id = touch.touchId.ReadValue();
                    isStill &= _hasStarted && _ids[down] == id && Vector2.Distance(_from[down], at) < SlackInUnits * scale;
                    if (!isStill)
                    {
                        _ids[down] = id;
                        _from[down] = at;
                    }
                }

                down++;
            }

            same = isStill && down == Fingers;
            _hasStarted = down == Fingers;
            return down;
        }
    }
}
