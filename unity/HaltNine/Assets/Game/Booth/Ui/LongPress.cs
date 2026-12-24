#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Calls back when a finger rests on something, and swallows the tap that would follow.</summary>
    internal sealed class LongPress : Manipulator
    {
        private const long HoldMilliseconds = 450;
        private const float Slack = 10f;

        private readonly Action _held;
        private IVisualElementScheduledItem? _waiting;
        private Vector2 _from;
        private bool _wasHeld;

        public LongPress(Action held)
        {
            _held = held;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
        }

        private void OnDown(PointerDownEvent e)
        {
            _from = e.position;
            _wasHeld = false;
            _waiting?.Pause();
            _waiting = target.schedule.Execute(() =>
            {
                _wasHeld = true;
                _held();
            }).StartingIn(HoldMilliseconds);
        }

        private void OnMove(PointerMoveEvent e)
        {
            if (Vector2.Distance(_from, e.position) > Slack)
            {
                _waiting?.Pause();
            }
        }

        private void OnUp(PointerUpEvent e)
        {
            _waiting?.Pause();
            if (_wasHeld)
            {
                e.StopImmediatePropagation();
                target.ReleasePointer(e.pointerId);
            }
        }

        private void OnCancel(PointerCancelEvent e) => _waiting?.Pause();
    }
}
