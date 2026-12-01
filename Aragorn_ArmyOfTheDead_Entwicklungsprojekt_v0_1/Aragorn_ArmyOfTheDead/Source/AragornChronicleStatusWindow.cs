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
        internal string Title, Body;
        internal Quest Quest;
        internal LookTargets Target;
        internal bool Ready;
        internal float Progress = -1f;
        internal static int Active(IEnumerable<Pawn> pawns) =>
            pawns == null ? 0 : pawns.Count(p => p != null && p.Spawned && !p.Dead && !p.Downed);
        internal static ChronicleStatus For(Quest quest, Site site, bool completed, string title)
        {
            if (completed || quest == null || quest.Historical) return null;
            var s = new ChronicleStatus { Title = title, Quest = quest };
            if (site != null) s.Target = site;
            s.Ready = quest.State == QuestState.Ongoing && site != null && site.HasMap;
            s.Body = AragornText.T(quest.State == QuestState.NotYetAccepted ?
                "AR_UI_Accept" : "AR_UI_Travel");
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
                    string progress = status.Progress >= 0f ?
                        "\n" + AragornText.F("AR_Notify_ProgressPercent",
                            Mathf.FloorToInt(status.Progress * 100f)) : "";
                    quest.description = AragornNotificationUI.Accent(
                        AragornText.T("AR_Notify_CurrentStatus"), AragornNotificationUI.Gold) +
                        "\n" + status.Body + progress + "\n\n" +
                        AragornNotificationUI.FormatBody(quest.description);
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
