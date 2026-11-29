using System;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Preserve native letter classes and scope the visual override to our own
    // marked letters and the four exact Aragorn quest roots. Quest.End links its
    // native completion/failure letters to the quest, including older saves.
    [HarmonyPatch(typeof(ChoiceLetter), nameof(ChoiceLetter.OpenLetter))]
    internal static class AragornChronicleLetterPatch
    {
        private static readonly string[] Markers = {
            "<color=#E1CF9D>Die Chronik der Eide</color>\n\n",
            "<color=#E1CF9D>Chronicle of the Oaths</color>\n\n"
        };

        private static bool Prefix(ChoiceLetter __instance) =>
            TryOpen(__instance, false);

        internal static bool TryOpen(ChoiceLetter letter, bool offer)
        {
            if (letter == null || letter.GetType() !=
                (offer ? typeof(NewQuestLetter) : typeof(StandardLetter)))
                return true;
            bool ownedQuest = AragornNotificationUI.OwnsQuest(letter.quest);
            if (offer && !ownedQuest) return true;
            string body = letter.Text.RawText ?? "";
            bool marked = false;
            foreach (string marker in Markers)
            {
                if (!body.StartsWith(marker, StringComparison.Ordinal)) continue;
                body = body.Substring(marker.Length);
                marked = true;
                break;
            }
            if (!ownedQuest && !marked) return true;
            if (offer)
            {
                if (!string.IsNullOrEmpty(letter.quest.description))
                    body = letter.quest.description;
                if (letter.quest.State == QuestState.NotYetAccepted)
                    body += "\n\n" + AragornText.T("AR_UI_Accept");
            }
            if (string.IsNullOrEmpty(body)) return true;
            try
            {
                Find.WindowStack.Add(new AragornChronicleWindow(letter, body, offer));
                return false;
            }
            catch (Exception ex)
            {
                Log.Warning("[Aragorn] Chronicle dialog fallback: " + ex);
                return true;
            }
        }
    }

    // NewQuestLetter overrides OpenLetter rather than using ChoiceLetter's
    // normal dialogue path. Its native quest menu still handles acceptance.
    [HarmonyPatch(typeof(NewQuestLetter), nameof(NewQuestLetter.OpenLetter))]
    internal static class AragornChronicleQuestOfferPatch
    {
        private static bool Prefix(NewQuestLetter __instance) =>
            AragornChronicleLetterPatch.TryOpen(__instance, true);
    }

    internal sealed class AragornChronicleWindow : Window
    {
        private static readonly Color Background = AragornUITheme.Background;
        private static readonly Color Header = AragornUITheme.Header;
        private static readonly Color Border = AragornUITheme.Border;
        private static readonly Color Primary = AragornUITheme.Primary;
        private static readonly Color Secondary = AragornUITheme.Secondary;
        private static readonly Color Light = AragornUITheme.Light;
        private const float Pad = 14f;
        private readonly ChoiceLetter letter;
        private readonly bool questOffer;
        private readonly string titleText;
        private readonly string bodyText;
        private readonly string confirmLabel;
        private readonly string cancelLabel;
        private readonly Action confirm;
        private Vector2 scroll;

        public override Vector2 InitialSize => new Vector2(
            Mathf.Min(620f, UI.screenWidth - 32f),
            Mathf.Min(560f, UI.screenHeight - 32f));

        public AragornChronicleWindow(ChoiceLetter source, string body, bool offer = false)
        {
            letter = source;
            questOffer = offer;
            titleText = offer && !string.IsNullOrEmpty(source.quest?.name) ?
                source.quest.name : source.Label.RawText;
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
            forcePause = !questOffer; // a quest preview does not force a new pause
            draggable = true;
        }

        internal static string Decorate(string body)
        {
            string[] headings = {
                "DEINE AUFGABEN", "DEINE AUFGABE", "DEIN ZIEL", "VORBEREITUNG",
                "ZIEL", "WICHTIG", "NÄCHSTER SCHRITT", "SO BAUST DU DIE BRÜCKE",
                "SO LÖST DU EIN SIEGEL", "YOUR OBJECTIVES", "YOUR OBJECTIVE",
                "PREPARATION", "OBJECTIVE", "IMPORTANT", "NEXT STEP",
                "HOW TO BUILD THE BRIDGE", "HOW TO BREAK A SEAL"
            };
            string[] lines = (body ?? "").Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string heading = line.Trim().TrimEnd(':').ToUpperInvariant();
                if (heading == "BELOHNUNG" || heading == "FREIGESCHALTET" ||
                    heading == "REWARD" || heading == "UNLOCKED")
                    lines[i] = AragornNotificationUI.Accent(line, AragornNotificationUI.Gold);
                else if (Array.IndexOf(headings, heading) >= 0)
                    lines[i] = AragornNotificationUI.Accent(line, AragornNotificationUI.Spirit);
            }
            return string.Join("\n", lines);
        }

        private string Category(out string color)
        {
            color = AragornNotificationUI.Spirit;
            if (letter == null) return AragornText.T("AR_UI_Dialogue");
            if (questOffer) return AragornText.T("AR_UI_QuestOffer");
            if (letter.def == LetterDefOf.PositiveEvent)
            {
                color = AragornNotificationUI.Gold;
                return AragornText.T("AR_UI_Success");
            }
            if (letter.def == LetterDefOf.ThreatBig || letter.def == LetterDefOf.NegativeEvent)
            {
                color = AragornUITheme.WarningHex;
                return letter.def == LetterDefOf.NegativeEvent && letter.quest?.Historical == true ?
                    AragornText.T("AR_UI_Failure") : AragornText.T("AR_UI_Danger");
            }
            return AragornText.T("AR_UI_Mission");
        }

        internal static void DrawLabel(Rect rect, string text)
        {
            AragornUITheme.DrawLabel(rect, text);
        }

        private bool Button(Rect rect, string label, bool primary = false)
        {
            return AragornUITheme.Button(rect, label, primary);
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
                DrawLabel(new Rect(x, rect.y + 30, width, titleHeight),
                    AragornNotificationUI.Accent(titleText, AragornNotificationUI.Gold));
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
                    // Native NewQuestLetter.OpenLetter removes the live offer
                    // after opening the quest tab, without accepting the quest.
                    if (questOffer && Find.LetterStack.LettersListForReading.Contains(letter))
                        Find.LetterStack.RemoveLetter(letter);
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
