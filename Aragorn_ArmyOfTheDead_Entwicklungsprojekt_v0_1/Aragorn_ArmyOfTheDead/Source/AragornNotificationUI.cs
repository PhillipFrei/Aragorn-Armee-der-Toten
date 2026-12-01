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

        // Semantic entry points own delivery policy. Gameplay supplies facts,
        // never a LetterDef or MessageTypeDef. Only offers and ordinary progress
        // are optional; decisions, warnings, attacks and outcomes are mandatory.
        private enum Category { Information, Success, Warning, Rejected, Critical, Failure, Sanction }

        private static LookTargets ValidTarget(LookTargets target) =>
            target != null && target.IsValid ? target : null;

        private static MessageTypeDef MessageType(Category category)
        {
            switch (category)
            {
                case Category.Success: return MessageTypeDefOf.PositiveEvent;
                case Category.Warning:
                case Category.Failure:
                case Category.Sanction: return MessageTypeDefOf.NegativeEvent;
                case Category.Rejected: return MessageTypeDefOf.RejectInput;
                case Category.Critical: return MessageTypeDefOf.ThreatBig;
                default: return MessageTypeDefOf.NeutralEvent;
            }
        }

        private static string CategoryColor(Category category)
        {
            switch (category)
            {
                case Category.Success: return Positive;
                case Category.Warning:
                case Category.Critical: return Warning;
                case Category.Rejected:
                case Category.Failure:
                case Category.Sanction: return Negative;
                default: return Spirit;
            }
        }

        // Sections are built from real event data. No fabricated headings or
        // empty blocks; the native letter already supplies a title and actions.
        internal static string Section(string heading, string body, string color = Spirit)
        {
            if (string.IsNullOrWhiteSpace(body)) return "";
            return Accent(heading, color) + "\n" + body;
        }

        internal static string Value(string label, string value, string color = Gold) =>
            label + ": " + Accent(value, color);

        internal static string Body(params string[] paragraphs) =>
            string.Join("\n\n", Array.FindAll(paragraphs, x => !string.IsNullOrWhiteSpace(x)));

        internal static string Next(string body) =>
            Section(AragornText.T("AR_UI_Next"), body);

        private static string Title(string title, Quest quest)
        {
            if (string.IsNullOrWhiteSpace(quest?.name) || title == quest.name) return title;
            return quest.name + " — " + title;
        }

        public static void Offer(Quest quest, bool manual = false)
        {
            if (quest == null || quest.State != QuestState.NotYetAccepted) return;
            if (manual || AragornMod.Config?.notifyOffers != false)
                QuestUtility.SendLetterQuestAvailable(quest);
        }

        public static void Accepted(Quest quest, LookTargets target)
        {
            if (quest != null)
                Feedback(AragornText.F("AR_Notify_Accepted", quest.name), target);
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
            Feedback(body, target != null && target.Spawned && !target.Destroyed ?
                (LookTargets)target : null);
        }

        public static void Feedback(string body, LookTargets target = null) =>
            Message(body, target, Category.Information);
        public static void SuccessFeedback(string body, LookTargets target = null) =>
            Message(body, target, Category.Success);
        public static void Warn(string body, LookTargets target = null) =>
            Message(body, target, Category.Warning);
        public static void Reject(string body, LookTargets target = null) =>
            Message(body, target, Category.Rejected);
        // An explicitly triggered, already visible combat event is a short
        // threat notification. Independent attack waves use a threat letter.
        public static void CombatFeedback(string body, LookTargets target = null) =>
            Message(body, target, Category.Critical);

        public static void Success(string title, string body, LookTargets target, Quest quest = null) =>
            Report(title, body, target, quest, Category.Success);
        public static void Failure(string title, string body, LookTargets target, Quest quest = null) =>
            Report(title, body, target, quest, Category.Failure);
        public static void Technical(string title, string body, LookTargets target, Quest quest = null) =>
            Report(title, body, target, quest, Category.Warning);
        public static void Attack(string body, LookTargets target, Quest quest) =>
            Report(AragornText.T("AR_Notify_Attack"), body, target, quest, Category.Critical);
        public static void Encounter(string title, string body, LookTargets target, Quest quest) =>
            Report(title, body, target, quest, Category.Critical);

        public static void Sanction(string title, string body, LookTargets target, Quest quest, int delta) =>
            Report(title, body, target, quest, delta < 0 ? Category.Sanction : Category.Information);

        private static void Report(string title, string body, LookTargets target, Quest quest, Category category)
        {
            LetterDef type = category == Category.Critical ? LetterDefOf.ThreatBig :
                category == Category.Success ? LetterDefOf.PositiveEvent :
                category == Category.Failure || category == Category.Sanction ? LetterDefOf.NegativeEvent :
                LetterDefOf.NeutralEvent;
            Find.LetterStack.ReceiveLetter(Title(title, quest), FormatBody(body), type,
                ValidTarget(target), quest: quest);
        }

        private static string FormatMessage(string body, Category category)
        {
            if (string.IsNullOrWhiteSpace(body)) return "";
            const string prefix = "Aragorn:";
            if (body.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                body = body.Substring(prefix.Length).TrimStart();
            return Accent("Aragorn", CategoryColor(category)) + " · " + body;
        }

        private static void Message(string body, LookTargets target, Category category)
        {
            if (string.IsNullOrWhiteSpace(body)) return;
            var valid = ValidTarget(target);
            if (valid == null) Messages.Message(FormatMessage(body, category), MessageType(category));
            else Messages.Message(FormatMessage(body, category), valid, MessageType(category));
        }

        public static void Confirm(string title, string body, string accept, Action action, string cancel)
        {
            Find.WindowStack.Add(new Dialog_MessageBox(FormatBody(body), accept, action, cancel,
                () => { }, title));
        }
    }
}
