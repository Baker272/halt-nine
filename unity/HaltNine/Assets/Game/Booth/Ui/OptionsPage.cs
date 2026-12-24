#nullable enable
using System;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>Text size, motion, flashes and starting over.</summary>
    internal static class OptionsPage
    {
        /// <param name="isSure">True when the player has asked once to start over.</param>
        public static VisualElement Build(IDesk desk, bool isSure, Action changed, Action startOver, Action close)
        {
            Words words = desk.Words;
            VisualElement sizes = Make.Box("row");
            foreach (int size in Options.TextSizes)
            {
                sizes.Add(Make.Button(size + "%", () =>
                {
                    Options.TextSize = size;
                    changed();
                }, "small-button").When(Options.TextSize == size, "armed"));
            }

            return Make.Box("sheet").Holding(
                Make.Text(words.Options, "sheet-title"),
                Make.Text(words.TextSize, "chapter"),
                sizes,
                Make.Text(words.Motion, "chapter"),
                Make.Box("row").Holding(
                    Switch(words.ReducedMotion, Options.ReducedMotion, on => Options.ReducedMotion = on),
                    Switch(words.NoFlash, Options.NoFlash, on => Options.NoFlash = on)),
                Make.Text(words.Run, "chapter"),
                Make.Button(isSure ? words.ReallyNewRun : words.NewRun, startOver, "small-button").When(isSure, "armed"),
                Make.Button(words.Close, close, "main"));

            VisualElement Switch(string text, bool isOn, Action<bool> set) => Make.Button(text, () =>
            {
                set(!isOn);
                changed();
            }, "small-button").When(isOn, "armed");
        }
    }
}
