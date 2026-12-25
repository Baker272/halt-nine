#nullable enable
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// The feel of paper, wood and enamel on the flat screens. Each is a small see-through tile that lies
    /// over the colour from Booth.uss, and so weak that no word gets harder to read. Only for the eye.
    /// </summary>
    internal static class Grain
    {
        /// <summary>One dot of the grain is two units wide, like one dot of a sign.</summary>
        private const int Dots = 64;
        private const int UnitsPerDot = 2;

        /// <summary>The strongest a dot may get. Above this small text starts to flicker against it.</summary>
        private const float Strongest = 0.09f;

        private static Texture2D? _paper;
        private static Texture2D? _wood;
        private static Texture2D? _enamel;

        public static Texture2D Paper => Kept(ref _paper, "Paper grain", PaperDot);

        public static Texture2D Wood => Kept(ref _wood, "Wood grain", WoodDot);

        public static Texture2D Enamel => Kept(ref _enamel, "Enamel grain", EnamelDot);

        public static T Grained<T>(this T element, Texture2D grain)
            where T : VisualElement
        {
            element.style.backgroundImage = grain;
            element.style.backgroundRepeat = new BackgroundRepeat(Repeat.Repeat, Repeat.Repeat);
            element.style.backgroundSize = new BackgroundSize(Dots * UnitsPerDot, Dots * UnitsPerDot);
            return element;
        }

        /// <summary>What a kind of element is made of. Null when it is only a colour.</summary>
        internal static Texture2D? Of(string look) => look switch
        {
            "sheet" or "seal" => Paper,
            "tool" or "stamp" or "button" or "proof" or "lower" => Wood,
            "top" => Enamel,
            _ => null,
        };

        /// <summary>Short fibres that lie across, and a few specks.</summary>
        private static float PaperDot(int x, int y)
        {
            float fibre = Noise(x / 4, y, 1) - 0.5f;
            float speck = Noise(x, y, 2) > 0.985f ? -0.6f : 0f;
            return (fibre * 0.5f) + speck;
        }

        /// <summary>Long lines along the board, with a dark one now and then.</summary>
        private static float WoodDot(int x, int y)
        {
            float line = Noise(0, y, 3) - 0.55f;
            float along = Noise(x / 16, y, 4) - 0.5f;
            return (line + (along * 0.7f)) * 0.5f;
        }

        /// <summary>Smooth, with tiny pits.</summary>
        private static float EnamelDot(int x, int y) => Noise(x, y, 5) > 0.985f ? 0.12f : 0f;

        private static Texture2D Kept(ref Texture2D? kept, string name, Func<int, int, float> dot)
        {
            if (kept != null)
            {
                return kept;
            }

            var pixels = new Color[Dots * Dots];
            for (int i = 0; i < pixels.Length; i++)
            {
                float value = Mathf.Clamp(dot(i % Dots, i / Dots), -1f, 1f);
                float tone = value > 0f ? 1f : 0f;
                pixels[i] = new Color(tone, tone, tone, Mathf.Abs(value) * Strongest);
            }

            kept = new Texture2D(Dots, Dots, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave,
            };
            kept.SetPixels(pixels);
            kept.Apply(false, true);
            return kept;
        }

        /// <summary>From 0 to 1, the same at every start.</summary>
        private static float Noise(int x, int y, int kind)
        {
            unchecked
            {
                uint mixed = ((uint)x * 374761393u) + ((uint)y * 668265263u) + ((uint)kind * 2246822519u);
                mixed = (mixed ^ (mixed >> 13)) * 1274126177u;
                return ((mixed ^ (mixed >> 16)) & 0xFFFF) / 65535f;
            }
        }
    }
}
