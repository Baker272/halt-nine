#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Short ways to make the few kinds of elements the screens consist of. Looks are in Booth.uss.</summary>
    internal static class Make
    {
        public static VisualElement Box(params string[] classes) => With(new VisualElement(), classes);

        public static Label Text(string text, params string[] classes) => With(new Label(text), classes);

        /// <summary>Something to tap. It has nothing of Unity's own button look.</summary>
        public static VisualElement Tap(Action tapped, params string[] classes)
        {
            VisualElement element = Box(classes);
            element.AddToClassList("tap");
            element.AddManipulator(new Clickable(tapped));
            return element;
        }

        public static VisualElement Button(string text, Action tapped, params string[] classes)
        {
            VisualElement button = Tap(tapped, classes);
            button.AddToClassList("button");
            button.Grained(Array.IndexOf(classes, "main") >= 0 ? Grain.Enamel : Grain.Wood);
            button.Add(Text(text, "button-text"));
            return button;
        }

        public static VisualElement Sign(Texture2D sign, params string[] classes)
        {
            VisualElement element = Box(classes);
            element.AddToClassList("sign");
            element.style.backgroundImage = sign;
            element.pickingMode = PickingMode.Ignore;
            return element;
        }

        public static ScrollView Scroll(params string[] classes)
        {
            ScrollView scroll = With(new ScrollView(ScrollViewMode.Vertical), classes);
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            return scroll;
        }

        public static T Holding<T>(this T parent, params VisualElement[] children)
            where T : VisualElement
        {
            foreach (VisualElement child in children)
            {
                parent.Add(child);
            }

            return parent;
        }

        /// <summary>A long press says what the thing is. The tap that ends the press then does nothing.</summary>
        public static VisualElement Explained(this VisualElement element, IDesk desk, Func<string> text)
        {
            element.AddManipulator(new LongPress(() => desk.Explain(text())));
            return element;
        }

        public static T When<T>(this T element, bool isOn, string name)
            where T : VisualElement
        {
            element.EnableInClassList(name, isOn);
            return element;
        }

        private static T With<T>(T element, string[] classes)
            where T : VisualElement
        {
            foreach (string name in classes)
            {
                element.AddToClassList(name);
                if (Grain.Of(name) is { } grain)
                {
                    element.Grained(grain);
                }
            }

            return element;
        }
    }
}
