#nullable enable
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Looks for text that is cut off, things under other things and targets that are too small for a finger.</summary>
internal static class LayoutAudit
{
    private const float SmallestTarget = 48f;
    private const float SmallestPage = 96f;
    private const float Rounding = 1f;

    public static List<string> Of(VisualElement root)
    {
        var problems = new List<string>();
        Rect screen = root.worldBound;
        List<VisualElement> taps = root.Query(className: "tap").Where(IsShown).ToList();
        foreach (VisualElement tap in taps)
        {
            Rect box = tap.layout;
            if (box.width < SmallestTarget - Rounding || box.height < SmallestTarget - Rounding)
            {
                problems.Add(NameOf(tap) + " is only " + box.width.ToString("0") + " x " + box.height.ToString("0"));
            }
        }

        List<VisualElement> fixedTaps = taps.Where(tap => tap.GetFirstAncestorOfType<ScrollView>() == null).ToList();
        foreach (VisualElement tap in fixedTaps)
        {
            if (!Contains(screen, tap.worldBound))
            {
                problems.Add(NameOf(tap) + " leaves the screen");
            }

            foreach (VisualElement other in fixedTaps)
            {
                if (tap != other && !tap.Contains(other) && !other.Contains(tap) && Overlap(tap.worldBound, other.worldBound) > 8f)
                {
                    problems.Add(NameOf(tap) + " lies on " + NameOf(other));
                }
            }
        }

        foreach (ScrollView page in root.Query<ScrollView>(className: "page").ToList())
        {
            // A short page may be low when all of it shows.
            bool showsAll = page.contentContainer.worldBound.height <= page.worldBound.height + Rounding;
            if (page.worldBound.height < SmallestPage && !showsAll)
            {
                problems.Add("page " + page.name + " is only " + page.worldBound.height.ToString("0") + " high");
            }

            foreach (VisualElement tap in page.Query(className: "tap").ToList())
            {
                if (tap.worldBound.xMax > page.worldBound.xMax + Rounding)
                {
                    problems.Add(NameOf(tap) + " is wider than its page");
                }
            }
        }

        foreach (Label label in root.Query<Label>().ToList())
        {
            if (label.text.Length == 0 || !IsShown(label))
            {
                continue;
            }

            Rect room = label.contentRect;
            foreach (string word in label.text.Split(' '))
            {
                float needs = label.MeasureTextSize(word, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined).x;
                if (needs > room.width + Rounding)
                {
                    problems.Add("the word " + word + " does not fit in " + NameOf(label) + ", " + needs.ToString("0") + " in " + room.width.ToString("0"));
                }
            }

            float high = label.MeasureTextSize(label.text, room.width + 0.5f, VisualElement.MeasureMode.Exactly, 0f, VisualElement.MeasureMode.Undefined).y;
            if (high > room.height + 2f)
            {
                problems.Add("the text " + label.text + " is cut off, " + high.ToString("0") + " in " + room.height.ToString("0"));
            }

            // A box that does not grow with its text lets the text hang out. The badge with the cost is meant to.
            if (label.GetFirstAncestorOfType<ScrollView>() == null && !label.ClassListContains("cost") && !Contains(label.parent.worldBound, label.worldBound))
            {
                problems.Add("the text " + label.text + " hangs out of " + NameOf(label.parent));
            }
        }

        return problems;
    }

    private static bool IsShown(VisualElement element)
    {
        for (VisualElement? one = element; one != null; one = one.parent)
        {
            if (one.resolvedStyle.display == DisplayStyle.None || one.resolvedStyle.opacity <= 0f)
            {
                return false;
            }
        }

        return true;
    }

    private static bool Contains(Rect outer, Rect inner) =>
        inner.xMin >= outer.xMin - Rounding && inner.xMax <= outer.xMax + Rounding && inner.yMin >= outer.yMin - Rounding && inner.yMax <= outer.yMax + Rounding;

    private static float Overlap(Rect a, Rect b)
    {
        float width = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
        float height = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return width > 0f && height > 0f ? Mathf.Min(width, height) : 0f;
    }

    private static string NameOf(VisualElement element)
    {
        string text = element is Label label ? label.text : string.Join(" ", element.Query<Label>().ToList().Select(l => l.text));
        return "." + string.Join(".", element.GetClasses().Where(c => !c.StartsWith("unity"))) + " \"" + (text.Length > 40 ? text.Substring(0, 40) : text) + "\"";
    }
}
