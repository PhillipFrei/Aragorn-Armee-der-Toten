using System;
using System.Linq;
using RimWorld;
using Verse;
namespace AragornArmy
{
    public static class AragornThreat
    {
        public const int MaxEnemies = QuestThreatPolicy.MaxEnemies;
        public static float Danger => QuestThreatPolicy.Danger(AragornMod.Config?.questDangerMultiplier ?? 1f);
        private static IIncidentTarget Home() =>
            (IIncidentTarget)Find.Maps?.Where(m => m != null && m.IsPlayerHome)
                .OrderByDescending(m => m.wealthWatcher?.WealthTotal ?? 0f).FirstOrDefault() ?? Find.World;
        public static int EnemyCap()
        {
            try { return QuestThreatPolicy.Cap(Danger, Home().PlayerWealthForStoryteller, Find.Storyteller.difficulty.threatScale); }
            catch (Exception ex) { Log.WarningOnce("[Aragorn] Could not measure mission cap: " + ex.Message, 392766); return QuestThreatPolicy.Cap(Danger, 0f, 0f); }
        }
        public static float Points(float questBase)
        {
            try { return QuestThreatPolicy.Budget(QuestNativeThreat.Read(Home()), Danger, questBase); }
            catch (Exception ex) { Log.WarningOnce("[Aragorn] Could not measure native quest threat: " + ex.Message, 921461); return QuestThreatPolicy.Budget(35f, Danger, questBase); }
        }
        public static int CountAliveQuestHostiles(Map map, Faction faction)
        {
            if (map == null || faction == null) return 0;
            return map.mapPawns.AllPawnsSpawned.Count(p => p != null && !p.Dead && !p.Downed && p.Faction == faction);
        }
        public static int ScaleCount(Map map, Faction faction, int baseCount, float questBase)
        {
            int cap = EnemyCap(), existing = CountAliveQuestHostiles(map, faction);
            float budget = Points(questBase);
            int count = QuestThreatPolicy.Count(baseCount, budget, QuestThreatPolicy.Slots(cap, existing));
            Log.Message("[Aragorn] Quest threat: danger=" + Danger + ", budget=" + budget + ", cap=" + cap + ", existing=" + existing + ", requested=" + count);
            return count;
        }
        public static bool HasPlayerPawns(Map map) =>
            map != null && map.mapPawns.AllPawnsSpawned.Any(p =>
                p != null && !p.Dead && p.Faction == Faction.OfPlayer && p.RaceProps.Humanlike && !GhostDefinitions.IsGhost(p));
    }
}
