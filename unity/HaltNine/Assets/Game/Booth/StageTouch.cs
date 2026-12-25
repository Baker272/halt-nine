#nullable enable
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>What a finger or the mouse does on the part of the screen that shows the booth.</summary>
    internal sealed class StageTouch
    {
        private const float TapSlack = 14f;
        private const float LongestTap = 0.6f;
        private const float FullPull = 130f;

        /// <summary>
        /// A finger that was silent for this long, and that no screen feels any more, does not keep the next
        /// one from working. A finger that only holds still is silent too, so time alone proves nothing.
        /// </summary>
        private const float Forgotten = 1.5f;

        /// <summary>After this long even a finger that the screen still reports is given up for the next one.</summary>
        private const float LongestRest = 6f;

        private readonly VisualElement _stage;
        private readonly BoothSet _booth;
        private readonly Func<Vector2, Ray> _rayThrough;
        private int? _pointer;
        private Vector2 _from;
        private Ray _ray;
        private float _since;
        private float _lastHeard;
        private bool _canBeTap;
        private bool _holdsLever;

        public StageTouch(VisualElement stage, BoothSet booth, Func<Vector2, Ray> rayThrough)
        {
            _stage = stage;
            _booth = booth;
            _rayThrough = rayThrough;
            stage.RegisterCallback<PointerDownEvent>(e => Down(e.pointerId, e.position));
            stage.RegisterCallback<PointerMoveEvent>(e => Move(e.pointerId, e.position));
            stage.RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, e.position));
            stage.RegisterCallback<PointerCancelEvent>(e => LetGo(e.pointerId));
        }

        /// <summary>Something flat covers the booth, or it is moving, so that a tap could not mean what is under it.</summary>
        public Func<bool> IsBlocked { get; set; } = () => false;

        /// <summary>How many fingers and mouse buttons are down right now, the one that just came down with them.</summary>
        public Func<int> FingersDown { get; set; } = CountFingers;

        public Func<bool> CanGrabPapers { get; set; } = () => false;

        public Func<bool> CanPullLever { get; set; } = () => false;

        public Action<Ray>? Tapped { get; set; }

        /// <summary>From 0 to 1 while the lever is pulled.</summary>
        public Action<float>? LeverMoved { get; set; }

        public Action? LeverPulled { get; set; }

        /// <summary>
        /// Lets go of everything, as when a call comes in or the phone is folded with a finger on it. The
        /// end of such a touch may never arrive.
        /// </summary>
        public void Forget()
        {
            if (_pointer is { } pointer)
            {
                LetGo(pointer);
            }
        }

        internal void Down(int pointer, Vector2 at)
        {
            float silent = Time.unscaledTime - _lastHeard;
            if (pointer == _pointer || silent > LongestRest || (silent > Forgotten && FingersDown() < 2))
            {
                Forget();
            }

            if (_pointer != null)
            {
                // A second finger means that this is no tap.
                _canBeTap = false;
                return;
            }

            _pointer = pointer;
            _from = at;
            _ray = _rayThrough(at);
            _since = Time.unscaledTime;
            _lastHeard = _since;
            _canBeTap = !IsBlocked();
            if (!_canBeTap)
            {
                return;
            }

            _holdsLever = CanPullLever() && _booth.IsLeverAt(_ray);
            if (_holdsLever || (CanGrabPapers() && _booth.WhatIsAt(_ray).Kind == TouchedKind.Paper && _booth.Papers.Grab(_ray)))
            {
                _stage.CapturePointer(pointer);
            }
        }

        internal void Move(int pointer, Vector2 at)
        {
            if (pointer != _pointer)
            {
                return;
            }

            _lastHeard = Time.unscaledTime;
            if (_holdsLever)
            {
                float pull = (at.y - _from.y) / FullPull;
                LeverMoved?.Invoke(Mathf.Clamp01(pull));
                if (_booth.PullLeverBy(pull))
                {
                    _holdsLever = false;
                    _canBeTap = false;
                    LeverPulled?.Invoke();
                }

                return;
            }

            _booth.Papers.Drag(_rayThrough(at));
        }

        internal void Up(int pointer, Vector2 at)
        {
            if (pointer != _pointer)
            {
                return;
            }

            bool isTap = _canBeTap && Vector2.Distance(_from, at) < TapSlack && Time.unscaledTime - _since < LongestTap;
            LetGo(pointer);
            if (isTap)
            {
                // What the finger went down on counts, not what is there now.
                Tapped?.Invoke(_ray);
            }
        }

        private static int CountFingers()
        {
            int fingers = Mouse.current != null && Mouse.current.leftButton.isPressed ? 1 : 0;
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Touchscreen screen)
                {
                    foreach (TouchControl touch in screen.touches)
                    {
                        fingers += touch.isInProgress ? 1 : 0;
                    }
                }
            }

            return fingers;
        }

        private void LetGo(int pointer)
        {
            if (pointer != _pointer)
            {
                return;
            }

            _pointer = null;
            _holdsLever = false;
            LeverMoved?.Invoke(0f);
            _booth.LetLeverGo();
            _booth.Papers.Release();
            if (_stage.HasPointerCapture(pointer))
            {
                _stage.ReleasePointer(pointer);
            }
        }
    }
}
