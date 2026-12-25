#if HALT_DEBUG || UNITY_EDITOR
#nullable enable
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    // What the debug menu needs from the scene.
    public sealed partial class DayScene
    {
        internal ScreenShape Shape => _shape;

        internal VisualElement Root => document.rootVisualElement;

        /// <summary>Ends whatever is being shown, before the run changes under it.</summary>
        internal void EndShowForDebugging() => _shows.Skip();

        /// <summary>Saves how the screen looks now and gives it back.</summary>
        internal byte[] KeepView()
        {
            SaveView();
            return View.ToBytes();
        }

        /// <summary>Draws the run that is open now from nothing.</summary>
        /// <param name="view">From <see cref="KeepView"/>, or null.</param>
        internal void ShowOpenRun(byte[]? view)
        {
            View = ViewState.From(view, Now);
            _screen.ForgetPlaces();

            // People have numbers that count from 1 in every run, so the one from the last run has to go first.
            _booth.Show(null, View, atOnce: true);
            Draw(atOnce: true);
            SaveView();
        }
    }
}
#endif
