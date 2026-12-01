using System;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // One palette for settings, letters and live progress. No game state.
    internal static class AragornUITheme
    {
        internal const string GoldHex = "#E1CF9D";
        internal const string SpiritHex = "#97CFBB";
        internal const string LightHex = "#E5E9EF";
        internal const string MutedHex = "#B1C2B9";
        internal const string WarningHex = "#C77770";

        internal static readonly Color Background = new Color32(25, 35, 33, 255);
        internal static readonly Color Header = new Color32(38, 56, 50, 255);
        internal static readonly Color Border = new Color32(100, 124, 112, 255);
        internal static readonly Color Primary = new Color32(54, 89, 78, 255);
        internal static readonly Color Secondary = new Color32(41, 53, 48, 255);
        internal static readonly Color Light = new Color32(229, 233, 239, 255);
        internal static readonly Color Spirit = new Color32(151, 207, 187, 255);
        internal static readonly Color Gold = new Color32(225, 207, 157, 255);

        // Approved spacing in RimWorld logical GUI units. Native letters,
        // tooltip shells and job progress retain their original game layout.
        internal const float Inset = 16f;
        internal const float RowGap = 6f;
        internal const float ParagraphGap = 12f;
        internal const float SectionGap = 24f;
        internal const float ButtonGap = 8f;
        internal const float IconSize = 32f;
        internal const float ProgressHeight = 12f;

        internal static Texture2D Icon(string name) =>
            ContentFinder<Texture2D>.Get("Aragorn/Gizmos/" + name, false);

        internal static float LabelHeight(string text, float width, float minimum = 0f) =>
            Mathf.Max(minimum, Mathf.Ceil(Text.CalcHeight(text ?? "", Mathf.Max(1f, width))) + 2f);

        internal static void Panel(Rect rect, Color background) =>
            Widgets.DrawBoxSolidWithOutline(PixelRect(rect), background, Border, 1);

        internal static string Accent(string text, string color) =>
            "<color=" + color + ">" + text + "</color>";

        // Bind the exact RimWorld 1.6 string overload, avoiding a compile-time
        // dependency on the unrelated GUIContent overload. Native Widgets.Label
        // applies RimWorld's own fractional UI-scale correction.
        private static readonly Action<Rect, string> NativeLabel = BindNativeLabel();

        private static Action<Rect, string> BindNativeLabel()
        {
            try
            {
                var method = typeof(Widgets).GetMethod("Label", new[] { typeof(Rect), typeof(string) });
                if (method != null)
                    return (Action<Rect, string>)Delegate.CreateDelegate(typeof(Action<Rect, string>), method);
            }
            catch (Exception ex)
            {
                Log.Warning("[Aragorn] Native label binding unavailable: " + ex.Message);
            }
            Log.WarningOnce("[Aragorn] Native label unavailable; using native listing fallback.", 197514);
            return null;
        }

        internal static Rect PixelRect(Rect rect)
        {
            float scale = Mathf.Max(.1f, Prefs.UIScale);
            float x = Mathf.Round(rect.xMin * scale) / scale;
            float y = Mathf.Round(rect.yMin * scale) / scale;
            float right = Mathf.Round(rect.xMax * scale) / scale;
            float bottom = Mathf.Round(rect.yMax * scale) / scale;
            return new Rect(x, y, Mathf.Max(0f, right - x), Mathf.Max(0f, bottom - y));
        }

        internal static void DrawLabel(Rect rect, string text)
        {
            // The native string overload handles text scaling itself. Avoid
            // extra GUI transforms, font textures or a second paint pass.
            if (NativeLabel != null)
            {
                NativeLabel(rect, text);
                return;
            }
            var listing = new Listing_Standard();
            listing.Begin(rect);
            listing.Label(text);
            listing.End();
        }

        internal static bool Button(Rect rect, string label, bool primary = false)
        {
            rect = PixelRect(rect);
            return Widgets.CustomButtonText(ref rect, label, primary ? Primary : Secondary,
                Light, Border, cacheHeight: false, borderSize: 1f);
        }

        internal static void Progress(Rect rect, float fraction)
        {
            rect = PixelRect(rect);
            if (rect.width <= 2f || rect.height <= 2f) return;
            Widgets.DrawBoxSolidWithOutline(rect, Background, Border, 1);
            float fractionSafe = float.IsNaN(fraction) ? 0f : Mathf.Clamp01(fraction);
            Rect interior = rect.ContractedBy(1f);
            Rect fill = PixelRect(new Rect(interior.x, interior.y,
                interior.width * fractionSafe, interior.height));
            if (fractionSafe > 0f && fill.width > 0f && fill.height > 0f)
                Widgets.DrawBoxSolid(fill, Gold);
        }
    }
}
