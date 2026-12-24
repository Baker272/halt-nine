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
                sizes.Add(Make.Button(words.Ui("percent", ("number", size)), () =>
                {
                    Options.TextSize = size;
                    changed();
                }, "small-button").When(Options.TextSize == size, "armed"));
            }

            return Make.Box("sheet").Holding(
                Make.Text(words.Ui("options"), "sheet-title"),
                Make.Text(words.Ui("text_size"), "chapter"),
                sizes,
                Make.Text(words.Ui("motion"), "chapter"),
                Make.Box("row").Holding(
                    Switch(words.Ui("reduced_motion"), Options.ReducedMotion, on => Options.ReducedMotion = on),
                    Switch(words.Ui("no_flash"), Options.NoFlash, on => Options.NoFlash = on)),
                Make.Text(words.Ui("run"), "chapter"),
                Make.Button(isSure ? words.Ui("new_run.sure") : words.Ui("new_run"), startOver, "small-button").When(isSure, "armed"),
                Make.Button(words.Ui("close"), close, "main"));

            VisualElement Switch(string text, bool isOn, Action<bool> set) => Make.Button(text, () =>
            {
                set(!isOn);
                changed();
            }, "small-button").When(isOn, "armed");
        }
    }
}
