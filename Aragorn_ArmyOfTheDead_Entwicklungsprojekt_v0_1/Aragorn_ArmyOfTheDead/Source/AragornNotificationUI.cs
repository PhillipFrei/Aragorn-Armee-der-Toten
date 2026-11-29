using System;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // One scoped entry point for presentation. Native messages and letters keep
    // their types, sound, map/world targets, urgency, archive and save data.
    internal static class AragornNotificationUI
    {
        internal const string Gold = AragornUITheme.GoldHex;
        internal const string Spirit = AragornUITheme.SpiritHex;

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
                default:
                    return false;
            }
        }

        public static string FormatBody(string body) =>
            Accent(AragornText.T("AR_UI_Chronicle"), Gold) + "\n\n" + body;

        public static string Tooltip(string body) =>
            FormatBody(AragornChronicleWindow.Decorate(body));

        public static string Unavailable(string reason) =>
            string.IsNullOrEmpty(reason) ? reason : Accent(reason, AragornUITheme.WarningHex);

        public static void Offer(Quest quest) =>
            QuestUtility.SendLetterQuestAvailable(quest);

        public static void Letter(string title, string body, LetterDef type, LookTargets targets, Quest quest = null)
        {
            Find.LetterStack.ReceiveLetter(title, FormatBody(body), type, targets, quest: quest);
        }

        internal static string FormatMessage(string body, MessageTypeDef type)
        {
            if (string.IsNullOrEmpty(body)) return body;
            string color = type == MessageTypeDefOf.PositiveEvent ? Gold :
                type == MessageTypeDefOf.RejectInput || type == MessageTypeDefOf.NegativeEvent ||
                type == MessageTypeDefOf.ThreatBig || type == MessageTypeDefOf.ThreatSmall ?
                AragornUITheme.WarningHex : Spirit;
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
    }
}
