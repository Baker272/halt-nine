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

            return Make.Box("sheet").Holding(
                Make.Text(words.Ui("options"), "sheet-title"),
                Make.Text(words.Ui("text_size"), "chapter"),
                Choice(Options.TextSizes, Options.TextSize, size => Options.TextSize = size),
                Make.Text(words.Ui("sound"), "chapter"),
                Choice(Options.Volumes, Options.SoundVolume, volume => Options.SoundVolume = volume),
                Make.Text(words.Ui("music"), "chapter"),
                Choice(Options.Volumes, Options.MusicVolume, volume => Options.MusicVolume = volume),
                Make.Text(words.Ui("motion"), "chapter"),
                Make.Box("row").Holding(
                    Switch(words.Ui("reduced_motion"), Options.ReducedMotion, on => Options.ReducedMotion = on),
                    Switch(words.Ui("no_flash"), Options.NoFlash, on => Options.NoFlash = on),
                    Switch(words.Ui("haptics"), Options.Haptics, on => Options.Haptics = on)),
                Make.Text(words.Ui("run"), "chapter"),
                Make.Button(isSure ? words.Ui("new_run.sure") : words.Ui("new_run"), startOver, "small-button").When(isSure, "armed"),
                Make.Button(words.Ui("close"), close, "main"));

            VisualElement Choice(int[] all, int now, Action<int> set)
            {
                VisualElement row = Make.Box("row");
                foreach (int one in all)
                {
                    row.Add(Make.Button(words.Ui("percent", ("number", one)), () =>
                    {
                        set(one);
                        changed();
                    }, "small-button").When(now == one, "armed"));
                }

                return row;
            }

            VisualElement Switch(string text, bool isOn, Action<bool> set) => Make.Button(text, () =>
            {
                set(!isOn);
                changed();
            }, "small-button").When(isOn, "armed");
        }
    }
}
