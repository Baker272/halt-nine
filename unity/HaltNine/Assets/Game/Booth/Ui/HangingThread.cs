#nullable enable
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>The thread between two facts that are held against each other. It is pulled tight, sags and sways to rest.</summary>
    internal sealed class HangingThread : VisualElement
    {
        private const long FrameMilliseconds = 16;
        private const float Sag = 15f;
        private const float Knot = 3.5f;

        private readonly Spring _sag = new Spring(2.2f, 0.16f, 0.05f);
        private readonly IVisualElementScheduledItem _moving;

        /// <param name="isNew">False when it already hung there before the screen was drawn again.</param>
        public HangingThread(bool isNew)
        {
            AddToClassList("hanging-thread");
            pickingMode = PickingMode.Ignore;
            _sag.JumpTo(isNew && !Options.ReducedMotion ? 0f : Sag);
            _sag.Target = Sag;
            generateVisualContent += Draw;
            _moving = schedule.Execute(Move).Every(FrameMilliseconds);
        }

        /// <summary>It hangs at rest.</summary>
        internal bool IsStill => _sag.IsStill;

        private void Move(TimerState time)
        {
            if (_sag.IsStill)
            {
                _moving.Pause();
                return;
            }

            _sag.Tick(time.deltaTime / 1000f);
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect box = contentRect;
            var left = new Vector2(Knot, box.height * 0.3f);
            var right = new Vector2(box.width - Knot, box.height * 0.3f);
            Painter2D painter = context.painter2D;

            // The colour comes from the style sheet, like all others.
            painter.strokeColor = resolvedStyle.color;
            painter.fillColor = resolvedStyle.color;
            painter.lineWidth = 2f;
            painter.BeginPath();
            painter.MoveTo(left);
            painter.QuadraticCurveTo(new Vector2(box.width / 2f, left.y + (_sag.Value * 2f)), right);
            painter.Stroke();
            foreach (Vector2 end in new[] { left, right })
            {
                painter.BeginPath();
                painter.Arc(end, Knot, 0f, 360f);
                painter.Fill();
            }
        }
    }
}
