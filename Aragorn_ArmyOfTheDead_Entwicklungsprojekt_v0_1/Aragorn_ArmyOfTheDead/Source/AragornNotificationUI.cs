using System;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // Native RimWorld delivery only. The theme is text content, not a window.
    internal static class AragornNotificationUI
    {
        internal const string Gold = AragornUITheme.GoldHex;
        internal const string Spirit = AragornUITheme.SpiritHex;
        internal const string Positive = "#A9E9B9";
        internal const string Warning = "#FFE09A";
        internal const string Negative = "#FFC0C3";

        internal static string Accent(string text, string color) =>
            AragornUITheme.Accent(text, color);

        internal static bool OwnsQuest(Quest quest)
        {
            switch (quest?.root?.defName)
            {
                case "AR_RescueAragornQuest":
                case "AR_ReforgeAndurilQuest":
                case "AR_GhostTrialQuest":
                case "AR_MechSilenceQuest":
                    return true;
                default: return false;
            }
        }

        // Localized headings, not extra decorative headings or a duplicated title.
        internal static string FormatBody(string body)
        {
            string[] headings = {
                "DEINE AUFGABEN", "DEINE AUFGABE", "DEIN ZIEL", "VORBEREITUNG",
                "ZIEL", "NÄCHSTER SCHRITT", "SO BAUST DU DIE BRÜCKE",
                "SO LÖST DU EIN SIEGEL", "YOUR OBJECTIVES", "YOUR OBJECTIVE",
                "PREPARATION", "OBJECTIVE", "NEXT STEP", "HOW TO BUILD THE BRIDGE",
                "HOW TO BREAK A SEAL", "AUFGABEN", "OBJECTIVES"
            };
            string[] lines = (body ?? "").Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string heading = lines[i].Trim().TrimEnd(':').ToUpperInvariant();
                string color = heading == "WICHTIG" || heading == "IMPORTANT" ? Warning :
                    heading == "BELOHNUNG" || heading == "FREIGESCHALTET" ||
                    heading == "REWARD" || heading == "UNLOCKED" ? Positive :
                    Array.IndexOf(headings, heading) >= 0 ? Spirit : null;
                if (color != null) lines[i] = Accent(lines[i], color);
            }
            return string.Join("\n", lines);
        }

        public static string Tooltip(string body) => FormatBody(body);
        public static string Unavailable(string reason) =>
            string.IsNullOrEmpty(reason) ? reason : Accent(reason, Negative);

        // These are permanent offers: disabling their alert does not hide,
        // decline or accept the quest. The native quest book remains available.
        public static void Offer(Quest quest)
        {
            if (AragornMod.Config?.notifyOffers != false)
                QuestUtility.SendLetterQuestAvailable(quest);
        }

        public static void Accepted(Quest quest, LookTargets target)
        {
            if (quest == null) return;
            Message(AragornText.F("AR_Notify_Accepted", quest.name), target, MessageTypeDefOf.NeutralEvent);
        }

        public static void Progress(string key, string body, Thing target, Quest quest)
        {
            if (AragornMod.Config?.notifyProgress == false) return;
            var ledger = Current.Game?.GetComponent<AragornNotificationLedger>();
            if (ledger != null && quest != null)
                ledger.Record(key, body, target, quest);
            else
                ProgressNow(body, target);
        }

        internal static void ProgressNow(string body, Thing target)
        {
            if (AragornMod.Config?.notifyProgress == false) return;
            if (target != null && target.Spawned && !target.Destroyed)
                Message(body, target, MessageTypeDefOf.NeutralEvent);
            else
                Message(body, MessageTypeDefOf.NeutralEvent);
        }

        public static void Letter(string title, string body, LetterDef type, LookTargets targets, Quest quest = null)
        {
            Find.LetterStack.ReceiveLetter(title, FormatBody(body), type, targets, quest: quest);
        }

        public static void Attack(string body, LookTargets target, Quest quest)
        {
            string title = AragornText.T("AR_Notify_Attack");
            if (!string.IsNullOrEmpty(quest?.name)) title = quest.name + " — " + title;
            Letter(title, body, LetterDefOf.ThreatBig, target, quest);
        }

        internal static string FormatMessage(string body, MessageTypeDef type)
        {
            if (string.IsNullOrEmpty(body)) return body;
            string color = type == MessageTypeDefOf.PositiveEvent ? Positive :
                type == MessageTypeDefOf.RejectInput || type == MessageTypeDefOf.NegativeEvent ? Negative :
                type == MessageTypeDefOf.ThreatBig || type == MessageTypeDefOf.ThreatSmall ? Warning : Spirit;
            const string prefix = "Aragorn:";
            if (body.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                body = body.Substring(prefix.Length).TrimStart();
            return Accent("Aragorn", color) + " · " + body;
        }

        public static void Message(string body, MessageTypeDef type)
        {
            Messages.Message(FormatMessage(body, type), type);
        }

        public static void Message(string body, LookTargets targets, MessageTypeDef type)
        {
            Messages.Message(FormatMessage(body, type), targets, type);
        }

        public static void Confirm(string title, string body, string accept, Action action, string cancel)
        {
            Find.WindowStack.Add(new Dialog_MessageBox(FormatBody(body), accept, action, cancel,
                () => { }, title));
        }
    }
}
