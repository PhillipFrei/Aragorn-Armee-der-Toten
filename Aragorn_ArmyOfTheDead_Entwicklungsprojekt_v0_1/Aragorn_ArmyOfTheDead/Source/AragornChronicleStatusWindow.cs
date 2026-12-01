using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // Presentation only; reads live quest state, never advances quest objectives.
    internal sealed class ChronicleStatus
    {
        internal string Title, Body, Next, Reward, Brief;
        internal Site Site;
        internal Thing Focus;
        internal Quest Quest;
        internal LookTargets Target;
        internal bool Ready;
        internal float Progress = -1f;
        internal static string Step(string title, bool done, string detail = null) =>
            AragornNotificationUI.Value(title, AragornText.T(done ? "AR_Book_Done" : "AR_Book_Open"),
                done ? AragornNotificationUI.Positive : AragornNotificationUI.Gold) +
                (string.IsNullOrEmpty(detail) ? "" : "\n" + detail);
        internal static string Count(string label, int current, int total) =>
            AragornNotificationUI.Value(label, current + "/" + total,
                current >= total && total > 0 ? AragornNotificationUI.Positive : AragornNotificationUI.Gold);
        internal static int Active(IEnumerable<Pawn> pawns) =>
            pawns == null ? 0 : pawns.Count(p => p != null && p.Spawned && !p.Dead && !p.Downed);
        internal static ChronicleStatus For(Quest quest, Site site, bool completed, string title)
        {
            if (completed || quest == null || quest.Historical) return null;
            var s = new ChronicleStatus { Title = title, Quest = quest, Site = site };
            if (site != null) s.Target = site;
            s.Ready = quest.State == QuestState.Ongoing && site != null && site.HasMap;
            s.Next = AragornText.T(quest.State == QuestState.NotYetAccepted ?
                "AR_UI_Accept" : site == null ? "AR_Book_SitePending" : "AR_UI_Travel");
            return s;
        }
    }

    // The existing status readers feed the native quest book. No overlay window.
    internal static class AragornQuestBook
    {
        internal static bool IsMissionMap(Map map)
        {
            if (map == null || Current.Game == null) return false;
            return Current.Game.GetComponent<AragornRescueGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornForgeGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornGame>()?.ChronicleOnMap(map) == true ||
                Current.Game.GetComponent<AragornMechQuestGame>()?.ChronicleOnMap(map) == true;
        }

        internal static IEnumerable<ChronicleStatus> CurrentStatuses()
        {
            if (Current.Game == null) yield break;
            var rescue = Current.Game.GetComponent<AragornRescueGame>()?.Chronicle();
            var forge = Current.Game.GetComponent<AragornForgeGame>()?.Chronicle();
            var trial = Current.Game.GetComponent<AragornGame>()?.ChronicleTrial();
            var mech = Current.Game.GetComponent<AragornMechQuestGame>()?.Chronicle();
            foreach (var status in new[] { rescue, forge, trial, mech })
                if (status?.Quest != null && AragornNotificationUI.OwnsQuest(status.Quest))
                    yield return status;
        }

        // Use the mod's existing native QuestPart for both site and live target.
        // Never expose a hidden or destroyed object, or a target on another map.
        internal static Thing FocusFor(Site site)
        {
            if (site == null || !site.HasMap) return null;
            try
            {
                var focus = CurrentStatuses().FirstOrDefault(s => s.Site == site)?.Focus;
                return focus != null && focus.Spawned && !focus.Destroyed &&
                    focus.Map == site.Map && !focus.Position.Fogged(site.Map) ? focus : null;
            }
            catch (System.Exception ex)
            {
                Log.WarningOnce("[Aragorn] Quest target unavailable: " + ex.Message, 197513);
                return null;
            }
        }

        internal static void Open(Pawn viewer)
        {
            var statuses = CurrentStatuses().ToList();
            Map map = viewer?.Map;
            var rescue = Current.Game?.GetComponent<AragornRescueGame>();
            var forge = Current.Game?.GetComponent<AragornForgeGame>();
            var trial = Current.Game?.GetComponent<AragornGame>();
            var mech = Current.Game?.GetComponent<AragornMechQuestGame>();
            var selected = rescue?.ChronicleOnMap(map) == true ? rescue.Chronicle() :
                forge?.ChronicleOnMap(map) == true ? forge.Chronicle() :
                trial?.ChronicleOnMap(map) == true ? trial.ChronicleTrial() :
                mech?.ChronicleOnMap(map) == true ? mech.Chronicle() : statuses.FirstOrDefault();
            Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
            if (selected != null)
                (MainButtonDefOf.Quests.TabWindow as MainTabWindow_Quests)?.Select(selected.Quest);
        }
    }

    // Only during native Quest tab rendering: append current values to the
    // owned quest's description, then restore it even if rendering throws.
    // No serialized quest description or game state is changed.
    [HarmonyPatch(typeof(MainTabWindow_Quests), nameof(MainTabWindow_Quests.DoWindowContents))]
    internal static class AragornQuestBookLivePatch
    {
        private static void Prefix(out Dictionary<Quest, string> __state)
        {
            __state = new Dictionary<Quest, string>();
            try
            {
                foreach (var status in AragornQuestBook.CurrentStatuses())
                {
                    Quest quest = status.Quest;
                    if (quest.Historical || __state.ContainsKey(quest)) continue;
                    __state.Add(quest, quest.description);
                    // Current briefing replaces obsolete saved descriptions only
                    // while drawing. Historical and foreign quests stay untouched.
                    string brief = status.Brief ?? quest.description;
                    quest.description = AragornNotificationUI.Body(
                        !status.Ready || string.IsNullOrEmpty(status.Body) ?
                            AragornNotificationUI.FormatBody(brief) : "",
                        AragornNotificationUI.Section(AragornText.T("AR_Book_Objectives"), status.Body),
                        AragornNotificationUI.Next(status.Next),
                        status.Ready && !string.IsNullOrEmpty(status.Body) ?
                            AragornNotificationUI.Section(AragornText.T("AR_Book_Reward"), status.Reward,
                                AragornNotificationUI.Positive) : "");
                }
            }
            catch (System.Exception ex)
            {
                Restore(__state);
                Log.WarningOnce("[Aragorn] Native quest status unavailable: " + ex.Message, 197512);
            }
        }

        private static System.Exception Finalizer(System.Exception __exception, Dictionary<Quest, string> __state)
        {
            Restore(__state);
            return __exception;
        }

        private static void Restore(Dictionary<Quest, string> saved)
        {
            if (saved == null) return;
            foreach (var pair in saved) pair.Key.description = pair.Value;
            saved.Clear();
        }
    }
}
