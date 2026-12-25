#nullable enable
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// The row of tabs slides under its edges. A tab that is cut there keeps its place but loses its
    /// words, and a small arrow says that more of them follow. A tap on it opens its page as always.
    /// </summary>
    internal static class TabStrip
    {
        private const float Slack = 0.5f;

        /// <summary>Room for the arrow beside the open tab.</summary>
        private const float ArrowRoom = 16f;

        /// <summary>Brings a tab into view as whole as it can be, with as little sliding as possible.</summary>
        public static void SlideTo(ScrollView sliding, VisualElement tab)
        {
            float width = sliding.contentViewport.layout.width;

            // The row itself is only as wide as the window. The tabs stick out of it.
            VisualElement last = sliding.contentContainer[sliding.contentContainer.childCount - 1];
            float most = Mathf.Max(0f, last.layout.xMax + last.resolvedStyle.marginRight - width);
            float least = tab.layout.xMax + ArrowRoom - width;
            float offset = Mathf.Min(Mathf.Max(sliding.scrollOffset.x, least), tab.layout.xMin - ArrowRoom);
            sliding.scrollOffset = new Vector2(Mathf.Clamp(offset, 0f, most), 0f);
        }

        /// <param name="sliding">The row itself. Every child of it is a tab.</param>
        /// <param name="edges">Lies over the row and is as large.</param>
        public static void Follow(ScrollView sliding, out VisualElement edges)
        {
            Label left = Make.Text("\u2039", "tabs-more", "tabs-more-left");
            Label right = Make.Text("\u203A", "tabs-more", "tabs-more-right");
            left.pickingMode = PickingMode.Ignore;
            right.pickingMode = PickingMode.Ignore;
            edges = Make.Box("tabs-edges").Holding(left, right);
            edges.pickingMode = PickingMode.Ignore;
            sliding.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Look());
            sliding.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Look());
            sliding.horizontalScroller.valueChanged += _ => Look();

            void Look()
            {
                Rect seen = sliding.contentViewport.worldBound;
                if (sliding.panel == null || !(seen.width > 1f))
                {
                    return;
                }

                bool goesOnLeft = false;
                bool goesOnRight = false;
                foreach (VisualElement tab in sliding.contentContainer.Children())
                {
                    bool isCutLeft = false;
                    bool isCutRight = false;
                    foreach (VisualElement part in tab.Children())
                    {
                        isCutLeft |= part.worldBound.xMin < seen.xMin - Slack;
                        isCutRight |= part.worldBound.xMax > seen.xMax + Slack;
                    }

                    foreach (VisualElement part in tab.Children())
                    {
                        part.style.opacity = isCutLeft || isCutRight ? 0f : 1f;
                    }

                    goesOnLeft |= isCutLeft;
                    goesOnRight |= isCutRight;
                }

                left.style.opacity = goesOnLeft ? 1f : 0f;
                right.style.opacity = goesOnRight ? 1f : 0f;
            }
        }
    }
}
