using UnityEngine;
using Verse;

namespace AragornArmy
{
    // One palette for settings, letters and live progress. No game state.
    internal static class AragornUITheme
    {
        internal const string GoldHex = "#E1CF9D";
        internal const string SpiritHex = "#97CFBB";
        internal const string LightHex = "#E3EFE7";
        internal const string MutedHex = "#B1C2B9";
        internal const string WarningHex = "#C77770";

        internal static readonly Color Background = new Color32(25, 35, 33, 255);
        internal static readonly Color Header = new Color32(38, 56, 50, 255);
        internal static readonly Color Border = new Color32(100, 124, 112, 255);
        internal static readonly Color Primary = new Color32(54, 89, 78, 255);
        internal static readonly Color Secondary = new Color32(41, 53, 48, 255);
        internal static readonly Color Light = new Color32(227, 239, 231, 255);
        internal static readonly Color Spirit = new Color32(151, 207, 187, 255);

        internal static string Accent(string text, string color) =>
            "<color=" + color + ">" + text + "</color>";

        internal static void DrawLabel(Rect rect, string text)
        {
            var listing = new Listing_Standard();
            listing.Begin(rect);
            listing.Label(text);
            listing.End();
        }

        internal static bool Button(Rect rect, string label, bool primary = false) =>
            Widgets.CustomButtonText(ref rect, label, primary ? Primary : Secondary,
                Light, Border, cacheHeight: false, borderSize: 1f);
    }
}
