#nullable enable
using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
#endif

namespace HaltNine.Booth
{
    internal enum Pulse
    {
        /// <summary>One flap, one notch of a dial.</summary>
        Tick,

        /// <summary>The lever passes its notch, a latch opens.</summary>
        Click,

        /// <summary>Something heavy lands.</summary>
        Thump,
    }

    /// <summary>
    /// Small knocks in the hand. They use the phone's own set of touch effects, which needs no
    /// permission and follows what the owner chose in the phone's settings.
    /// </summary>
    internal static class Haptics
    {
        /// <summary>A knock was due, also on devices that have none. For tests.</summary>
        internal static event Action<Pulse>? Due;

        public static void Play(Pulse pulse)
        {
            Due?.Invoke(pulse);
            if (!Options.Haptics)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            // CLOCK_TICK, KEYBOARD_TAP and LONG_PRESS of Android's HapticFeedbackConstants.
            int effect = pulse == Pulse.Tick ? 4 : pulse == Pulse.Click ? 3 : 0;
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using AndroidJavaObject window = activity.Call<AndroidJavaObject>("getWindow");
                using AndroidJavaObject view = window.Call<AndroidJavaObject>("getDecorView");
                view.Call<bool>("performHapticFeedback", effect);
                activity.Dispose();
            }));
#endif
        }
    }
}
