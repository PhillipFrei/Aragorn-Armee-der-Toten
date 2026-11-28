using RimWorld;
using Verse;

namespace AragornArmy
{
    // Attached to the three natural armor stats; armor is NOT attached to clothing.
    public class StatPartGhostNaturalArmor : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            Pawn pawn = req.Thing as Pawn;
            // The 13 dedicated races now define their armor in statBases.
            // Do not overwrite effective armor after Armor Integrity applies wear.
            // Legacy human-based spirits keep a fixed, wear-aware bonus.
            if (!GhostDefinitions.IsGhost(pawn) ||
                pawn.def.defName.StartsWith("AR_SpiritRace", System.StringComparison.Ordinal)) return;
            var wearDef = DefDatabase<HediffDef>.GetNamedSilentFail("AI_IntrinsicArmorWear");
            float wear = wearDef == null ? 0f :
                pawn.health?.hediffSet?.GetFirstHediffOfDef(wearDef)?.Severity ?? 0f;
            val += AragornSettings.FixedGhostArmorPercent / 100f *
                UnityEngine.Mathf.Clamp01(1f - wear);
        }
        public override string ExplanationPart(StatRequest req)
        {
            Pawn pawn = req.Thing as Pawn;
            return GhostDefinitions.IsGhost(pawn) &&
                !pawn.def.defName.StartsWith("AR_SpiritRace", System.StringComparison.Ordinal)
                ? AragornText.F("AR_Stat_Armor", AragornSettings.FixedGhostArmorPercent.ToString("0"))
                : null;
        }
    }

    // The status Hediff determines eligibility; this stat part supplies the live multiplier.
    public class StatPartKinglyCommand : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            Pawn pawn = req.Thing as Pawn;
            if (!GhostDefinitions.IsGhost(pawn) || (pawn.kindDef.defName == "AR_GhostKing" || pawn.kindDef.defName == "AR_GhostSpiritKing")) return;
            var def = DefDatabase<HediffDef>.GetNamedSilentFail("AR_KinglyCommand");
            if (def == null || pawn.health == null || !pawn.health.hediffSet.HasHediff(def)) return;
            float b = AragornMod.Config == null ? 2f : AragornMod.Config.kingBuff;
            // Reduced cooldown / aiming factor means faster attacks.
            if (parentStat == StatDefOf.MoveSpeed) val *= b;
            else val /= b;
        }
        public override string ExplanationPart(StatRequest req)
        {
            Pawn pawn = req.Thing as Pawn;
            if (!GhostDefinitions.IsGhost(pawn) || (pawn.kindDef.defName == "AR_GhostKing" || pawn.kindDef.defName == "AR_GhostSpiritKing")) return null;
            var def = DefDatabase<HediffDef>.GetNamedSilentFail("AR_KinglyCommand");
            if (def == null || pawn.health == null || !pawn.health.hediffSet.HasHediff(def)) return null;
            float b = AragornMod.Config == null ? 2f : AragornMod.Config.kingBuff;
            if (parentStat == StatDefOf.MoveSpeed)
                return AragornText.F("AR_Stat_KingSpeed", b.ToString("0.00"),
                    ((b - 1f) * 100f).ToString("0"));
            return AragornText.F("AR_Stat_KingAttack", (1f / b).ToString("0.00"),
                ((1f - 1f / b) * 100f).ToString("0"));
        }
    }
}
