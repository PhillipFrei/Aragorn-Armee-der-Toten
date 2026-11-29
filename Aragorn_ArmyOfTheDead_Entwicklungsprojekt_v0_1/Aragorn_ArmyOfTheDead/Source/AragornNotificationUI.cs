using RimWorld;
using Verse;

namespace AragornArmy
{
    // One scoped entry point for presentation. Native letters keep their history,
    // map/world targets, urgency, translations, and existing save representation.
    internal static class AragornNotificationUI
    {
        internal const string Gold = AragornUITheme.GoldHex;
        internal const string Spirit = AragornUITheme.SpiritHex;

        internal static string Accent(string text, string color) =>
            AragornUITheme.Accent(text, color);

        public static string FormatBody(string body) =>
            Accent(AragornText.T("AR_UI_Chronicle"), Gold) + "\n\n" + body;

        public static void Letter(string title, string body, LetterDef type, LookTargets targets, Quest quest = null)
        {
            Find.LetterStack.ReceiveLetter(title, FormatBody(body), type, targets, quest: quest);
        }

        public static void Message(string body, MessageTypeDef type)
        {
            Messages.Message(body, type);
        }

        public static void Message(string body, LookTargets targets, MessageTypeDef type)
        {
            Messages.Message(body, targets, type);
        }
    }
}
