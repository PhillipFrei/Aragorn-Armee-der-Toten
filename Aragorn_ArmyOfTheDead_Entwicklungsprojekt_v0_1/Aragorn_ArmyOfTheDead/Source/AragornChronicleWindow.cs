using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Only our standard informational letters are restyled. Their native
    // LetterDef, urgency, archive entry, target and serialized type are retained.
    [HarmonyPatch(typeof(ChoiceLetter), nameof(ChoiceLetter.OpenLetter))]
    internal static class AragornChronicleLetterPatch
    {
        private static readonly string[] Markers = {
            "<color=#E1CF9D>Die Chronik der Eide</color>\n\n",
            "<color=#E1CF9D>Chronicle of the Oaths</color>\n\n"
        };

        private static bool Prefix(ChoiceLetter __instance)
        {
            if (__instance == null || __instance.GetType() != typeof(StandardLetter))
                return true;
            string body = __instance.Text.RawText;
            if (string.IsNullOrEmpty(body)) return true;
            foreach (string marker in Markers)
            {
                if (!body.StartsWith(marker, StringComparison.Ordinal)) continue;
                try
                {
                    Find.WindowStack.Add(new AragornChronicleWindow(__instance,
                        body.Substring(marker.Length)));
                    return false;
                }
                catch (Exception ex)
                {
                    Log.Warning("[Aragorn] Chronicle dialog fallback: " + ex);
                    return true; // native letter remains available
                }
            }
            return true;
        }
    }

    internal sealed class AragornChronicleWindow : Window
    {
        private static readonly Color Background = new Color(.098f, .137f, .129f);
        private static readonly Color Header = new Color(.149f, .220f, .196f);
        private static readonly Color Border = new Color(.392f, .486f, .439f);
        private static readonly Color Primary = new Color(.212f, .349f, .306f);
        private static readonly Color Secondary = new Color(.161f, .208f, .188f);
        private static readonly Color Light = new Color(.89f, .94f, .91f);
        private const float Pad = 14f;
        private readonly ChoiceLetter letter;
        private readonly string titleText;
        private readonly string bodyText;
        private readonly string confirmLabel;
        private readonly string cancelLabel;
        private readonly Action confirm;
        private Vector2 scroll;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(620f, UI.screenWidth - 32f),
            Mathf.Min(560f, UI.screenHeight - 32f));

        public AragornChronicleWindow(ChoiceLetter source, string body)
        {
            letter = source;
            titleText = source.Label.RawText;
            bodyText = Decorate(body);
            Configure();
        }

        public AragornChronicleWindow(string title, string body, string accept,
            Action action, string cancel)
        {
            titleText = title;
            bodyText = Decorate(body);
            confirmLabel = accept;
            confirm = action;
            cancelLabel = cancel;
            Configure();
        }

        private void Configure()
        {
            doCloseX = true;
            closeOnCancel = true;
            closeOnAccept = false; // no accidental acceptance via Enter
            absorbInputAroundWindow = true;
            forcePause = true; // only an explicitly opened letter or smith dialogue
            draggable = true;
        }

        private static string Decorate(string body)
        {
            string[] headings = {
                "DEINE AUFGABEN", "DEINE AUFGABE", "DEIN ZIEL", "VORBEREITUNG",
                "ZIEL", "WICHTIG", "NÄCHSTER SCHRITT", "SO BAUST DU DIE BRÜCKE",
                "SO LÖST DU EIN SIEGEL", "YOUR OBJECTIVES", "YOUR OBJECTIVE",
                "PREPARATION", "OBJECTIVE", "IMPORTANT", "NEXT STEP",
                "HOW TO BUILD THE BRIDGE", "HOW TO BREAK A SEAL"
            };
            string[] lines = body.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line == "BELOHNUNG" || line == "FREIGESCHALTET" ||
                    line == "REWARD" || line == "UNLOCKED")
                    lines[i] = AragornNotificationUI.Accent(line, AragornNotificationUI.Gold);
                else if (Array.IndexOf(headings, line) >= 0)
                    lines[i] = AragornNotificationUI.Accent(line, AragornNotificationUI.Spirit);
            }
            return string.Join("\n", lines);
        }

        private string Category(out string color)
        {
            color = AragornNotificationUI.Spirit;
            if (letter == null) return AragornText.T("AR_UI_Dialogue");
            if (letter.def == LetterDefOf.PositiveEvent)
            {
                color = AragornNotificationUI.Gold;
                return AragornText.T("AR_UI_Success");
            }
            if (letter.def == LetterDefOf.ThreatBig || letter.def == LetterDefOf.NegativeEvent)
            {
                color = "#C77770";
                return AragornText.T("AR_UI_Danger");
            }
            return AragornText.T("AR_UI_Mission");
        }

        internal static void DrawLabel(Rect rect, string text)
        {
            // Listing_Standard avoids the GUIContent overload of Widgets.Label,
            // keeping the existing CoreModule-only Unity compile references.
            var listing = new Listing_Standard();
            listing.Begin(rect);
            listing.Label(text);
            listing.End();
        }

        private bool Button(Rect rect, string label, bool primary = false)
        {
            return Widgets.CustomButtonText(ref rect, label, primary ? Primary : Secondary,
                Light, Border, cacheHeight: false, borderSize: 1f);
        }

        public override void DoWindowContents(Rect rect)
        {
            GameFont oldFont = Text.Font;
            bool oldWrap = Text.WordWrap;
            try
            {
                Text.WordWrap = true;
                Text.Font = GameFont.Small;
                Widgets.DrawBoxSolidWithOutline(rect, Background, Border, 1);
                float x = rect.x + Pad;
                float width = rect.width - Pad * 2;
                Text.Font = GameFont.Medium;
                float titleHeight = Mathf.Max(30f, Text.CalcHeight(titleText, width) + 2f);
                float headerHeight = 62f + titleHeight;
                Text.Font = GameFont.Small;
                Widgets.DrawBoxSolid(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, headerHeight), Header);
                DrawLabel(new Rect(x, rect.y + 8, width, 24),
                    AragornNotificationUI.Accent(AragornText.T("AR_UI_Chronicle"), AragornNotificationUI.Gold));
                Text.Font = GameFont.Medium;
                DrawLabel(new Rect(x, rect.y + 30, width, titleHeight), titleText);
                Text.Font = GameFont.Small;
                string category = Category(out string categoryColor);
                DrawLabel(new Rect(x, rect.y + 32 + titleHeight, width, 24),
                    AragornNotificationUI.Accent(category, categoryColor));

                // Measure wrapped body at the actual viewport width; long
                // translations and small screens are scrollable, not clipped.
                float footer = 88f;
                Rect view = new Rect(x, rect.y + headerHeight + 10, width, Mathf.Max(30f, rect.height - headerHeight - 10 - footer));
                float contentWidth = view.width - 20;
                float contentHeight = Mathf.Max(view.height - 1,
                    Text.CalcHeight(bodyText, contentWidth) + 10);
                Widgets.BeginScrollView(view, ref scroll, new Rect(0, 0, contentWidth, contentHeight));
                try
                {
                    DrawLabel(new Rect(0, 0, contentWidth, contentHeight), bodyText);
                }
                finally { Widgets.EndScrollView(); }

                float y = rect.yMax - footer + 4f;
                Widgets.DrawLineHorizontal(x, y - 5, width, Border);
                float half = (width - 8) / 2f;
                if (confirm != null)
                {
                    if (Button(new Rect(x, y + 9, half, 36), confirmLabel, true))
                    {
                        Close();
                        confirm();
                        return;
                    }
                    if (Button(new Rect(x + half + 8, y + 9, half, 36), cancelLabel))
                        Close();
                    return;
                }

                bool canJump = letter.lookTargets != null && letter.lookTargets.IsValid &&
                    CameraJumper.CanJump(letter.lookTargets.PrimaryTarget);
                bool hasQuest = letter.quest != null;
                if (canJump && Button(new Rect(x, y, hasQuest ? half : width, 31),
                    AragornText.T("AR_UI_ShowTarget"), true))
                {
                    Close();
                    CameraJumper.TryJumpAndSelect(letter.lookTargets.PrimaryTarget);
                    return; // the letter is still available
                }
                if (hasQuest && Button(new Rect(canJump ? x + half + 8 : x, y,
                    canJump ? half : width, 31), AragornText.T("AR_UI_OpenQuest"), !canJump))
                {
                    Close();
                    Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
                    (MainButtonDefOf.Quests.TabWindow as MainTabWindow_Quests)?.Select(letter.quest);
                    return;
                }
                bool live = Find.LetterStack.LettersListForReading.Contains(letter);
                float bottomY = y + 38;
                if (live && Button(new Rect(x, bottomY, half, 31), AragornText.T("AR_UI_Later")))
                {
                    Close(); // keep unread letter in the stack
                    return;
                }
                if (Button(new Rect(live ? x + half + 8 : x, bottomY, live ? half : width, 31),
                    AragornText.T("AR_UI_Close")))
                {
                    if (live) Find.LetterStack.RemoveLetter(letter);
                    Close();
                }
            }
            finally
            {
                Text.Font = oldFont;
                Text.WordWrap = oldWrap;
            }
        }
    }
}
