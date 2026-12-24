#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Drag along it to look through the plate from the front to the back. A tap jumps there.</summary>
    internal sealed class SliceBar : VisualElement
    {
        private readonly VisualElement _knob = Make.Box("slice-knob");
        private readonly int _most;
        private readonly Action<int> _moved;
        private int _value;

        public SliceBar(int value, int most, Action<int> moved)
        {
            _most = most;
            _moved = moved;
            _value = value;
            AddToClassList("slice-bar");
            Add(Make.Box("slice-line"));
            Add(_knob);
            _knob.pickingMode = PickingMode.Ignore;
            Place();
            RegisterCallback<PointerDownEvent>(e =>
            {
                this.CapturePointer(e.pointerId);
                Follow(e.localPosition);
                e.StopPropagation();
            });
            RegisterCallback<PointerMoveEvent>(e =>
            {
                if (this.HasPointerCapture(e.pointerId))
                {
                    Follow(e.localPosition);
                    e.StopPropagation();
                }
            });
            RegisterCallback<PointerUpEvent>(e => this.ReleasePointer(e.pointerId));
        }

        private void Follow(Vector2 at)
        {
            float part = Mathf.Clamp01(at.x / Mathf.Max(1f, resolvedStyle.width));
            _value = Mathf.RoundToInt(part * (_most - 1));
            Place();
            _moved(_value);
        }

        private void Place()
        {
            _knob.style.left = Length.Percent(100f * Mathf.Max(0, _value) / _most);
            _knob.EnableInClassList("slice-off", _value < 0);
        }
    }
}
