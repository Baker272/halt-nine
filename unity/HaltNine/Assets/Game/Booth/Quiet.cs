#if UNITY_EDITOR || HALT_SELF_PLAY
#nullable enable
using UnityEngine;

namespace HaltNine.Booth
{
    /// <summary>
    /// Keeps the computer of whoever works on the game silent: every Play Mode in the Editor, with or
    /// without a window, and the app that plays itself. Only our own output is muted, never the system.
    /// This file is not in the game that people get, so nothing there can mute it by mistake.
    /// </summary>
    internal static class Quiet
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void MuteWhileWorking() => AudioListener.volume = 0f;
    }
}
#endif
