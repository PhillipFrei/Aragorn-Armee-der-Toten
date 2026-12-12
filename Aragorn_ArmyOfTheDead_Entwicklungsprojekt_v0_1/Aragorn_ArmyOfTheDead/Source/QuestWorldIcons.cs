using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace AragornArmy
{
    internal static class QuestWorldIcons
    {
        internal const string LegacyTrial = "AR_GhostTrialCamp";
        internal static readonly string[] TrialDefNames = {
            "AR_GhostTrialSwordCamp",
            "AR_GhostTrialArcherCamp",
            "AR_GhostTrialBombardierCamp",
            "AR_GhostTrialAxeCamp",
            "AR_GhostTrialCaptainCamp",
            "AR_GhostTrialKingCamp"
        };

        internal static SitePartDef TrialPart(int classIndex)
        {
            if (classIndex < 0 || classIndex >= TrialDefNames.Length) return null;
            return DefDatabase<SitePartDef>.GetNamedSilentFail(TrialDefNames[classIndex]);
        }

        private static readonly FieldInfo CachedMaterial = AccessTools.Field(typeof(Site), "cachedMat");

        internal static bool MigrateLegacyTrial(Site site, int classIndex)
        {
            if (site?.parts == null || site.parts.Count == 0) return false;
            SitePart part = site.parts[0];
            if (part?.def?.defName != LegacyTrial) return false;
            SitePartDef replacement = TrialPart(classIndex);
            if (replacement == null) return false;
            // Do not recreate the site or call Init: all six defs use the same
            // worker and parameters as the original legacy part.
            part.def = replacement;
            if (CachedMaterial != null) CachedMaterial.SetValue(site, null);
            return true;
        }
    }
}
