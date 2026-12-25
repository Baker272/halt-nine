#nullable enable
using UnityEngine.UIElements;

namespace HaltNine.Booth
{
    /// <summary>
    /// The Pressure that is left, cut into the pieces that one re-flip costs. It stands beside the number at
    /// the desk and at the Board alike, so that every tool is seen to eat from the same tank.
    /// </summary>
    internal static class SteamBar
    {
        /// <summary>More pieces than this would push the numbers off a closed phone.</summary>
        private const int Most = 8;

        /// <param name="price">What a re-flip costs. 0 when none can be bought.</param>
        public static VisualElement? Of(int pressure, int price)
        {
            if (price <= 0 || Options.HasBigText)
            {
                return null;
            }

            VisualElement bar = Make.Box("steam");
            int whole = pressure / price;
            for (int i = 0; i < whole && i < Most; i++)
            {
                bar.Add(Make.Box("steam-step", "steam-full"));
            }

            if (whole < Most)
            {
                // The last piece is hollow and only partly filled, so it differs by its shape too.
                VisualElement rest = Make.Box("steam-rest");
                rest.style.width = Length.Percent(pressure % price * 100f / price);
                bar.Add(Make.Box("steam-step").Holding(rest));
            }

            return bar;
        }
    }
}
