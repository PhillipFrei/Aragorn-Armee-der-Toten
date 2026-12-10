using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AragornArmy
{
    internal static class GhostArmorRules
    {
        public static float NormalizeMultiplier(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return 1f;
            return (float)(Math.Round(Math.Max(.5f, Math.Min(2f, value)) * 20f,
                MidpointRounding.AwayFromZero) / 20f);
        }

        public static float BasePercent(string kind)
        {
            switch (kind)
            {
                case "AR_GhostArcher": case "AR_GhostSpiritArcher01":
                case "AR_GhostSpiritArcher02": case "AR_GhostSpiritArcher03":
                case "AR_GhostGrenadier": case "AR_GhostSpiritGrenadier01":
                case "AR_GhostSpiritGrenadier02": return 450f;
                case "AR_GhostSword": case "AR_GhostSpiritSword01":
                case "AR_GhostSpiritSword02": case "AR_GhostSpiritSword03": return 512f;
                case "AR_GhostAxe": case "AR_GhostSpiritAxe01": case "AR_GhostSpiritAxe02": return 555f;
                case "AR_GhostCaptain": case "AR_GhostSpiritCaptain01": case "AR_GhostSpiritCaptain02": return 575f;
                case "AR_GhostKing": case "AR_GhostSpiritKing": return 600f;
                default: return 0f;
            }
        }

        public static float Bonus(string kind, bool enabled, float multiplier) =>
            enabled ? BasePercent(kind) * NormalizeMultiplier(multiplier) / 100f : 0f;
    }

    // Per-instance health stage: never edits a shared Def, and contributes before
    // Armor Integrity's StatPart multiplies the complete intrinsic armor value.
    public sealed class Hediff_GhostClassArmor : HediffWithComps
    {
        private HediffStage stage;
        private float cachedBonus = -1f;
        public override HediffStage CurStage
        {
            get
            {
                float bonus = GhostArmorRules.Bonus(pawn?.kindDef?.defName,
                    AragornMod.Config?.ghostArmorEnabled != false,
                    AragornMod.Config?.ghostArmorMultiplier ?? 1f);
                if (stage == null || cachedBonus != bonus)
                {
                    cachedBonus = bonus;
                    stage = new HediffStage { statOffsets = new List<StatModifier> {
                        new StatModifier { stat = StatDefOf.ArmorRating_Sharp, value = bonus },
                        new StatModifier { stat = StatDefOf.ArmorRating_Blunt, value = bonus },
                        new StatModifier { stat = StatDefOf.ArmorRating_Heat, value = bonus }
                    } };
                }
                return stage;
            }
        }
    }

    internal static class GhostArmor
    {
        internal static readonly HediffStage InactiveLegacyStage = new HediffStage();
        internal static void Ensure(Pawn pawn)
        {
            if (!GhostDefinitions.IsGhost(pawn) || pawn.health?.hediffSet == null) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("AR_GhostClassArmor");
            if (def == null) { Log.ErrorOnce("[Aragorn] Missing AR_GhostClassArmor.", 392761); return; }
            var effects = pawn.health.hediffSet.hediffs;
            foreach (Hediff old in effects.Where(h => h.def.defName == "AR_QuestArmor").ToList())
                pawn.health.RemoveHediff(old);
            var own = effects.Where(h => h.def == def).ToList();
            foreach (Hediff duplicate in own.Skip(1)) pawn.health.RemoveHediff(duplicate);
            if (own.Count == 0) pawn.health.AddHediff(HediffMaker.MakeHediff(def, pawn));
            // Does not touch injury severities or Armor Integrity's wear Hediffs.
            pawn.health.hediffSet.DirtyCache();
        }
    }

    // Retain AR_QuestArmor and the serialized HediffWithComps class in old saves.
    // Per-effect stages are evaluated before Armor Integrity applies wear.
    internal static class QuestArmorStages
    {
        private sealed class Cache
        {
            public Cache() { }
            public float bonus = -1f;
            public HediffStage stage;
        }
        private static readonly ConditionalWeakTable<Hediff, Cache> Stages = new ConditionalWeakTable<Hediff, Cache>();
        internal static float Bonus => AragornMod.Config?.questArmorEnabled == false ? 0f :
            AragornSettings.FixedQuestArmorPercent / 100f *
            GhostArmorRules.NormalizeMultiplier(AragornMod.Config?.questArmorMultiplier ?? 1f);
        internal static HediffStage For(Hediff effect)
        {
            Cache cache = Stages.GetOrCreateValue(effect);
            float bonus = Bonus;
            if (cache.stage == null || cache.bonus != bonus)
            {
                cache.bonus = bonus;
                cache.stage = new HediffStage { statOffsets = new List<StatModifier> {
                    new StatModifier { stat = StatDefOf.ArmorRating_Sharp, value = bonus },
                    new StatModifier { stat = StatDefOf.ArmorRating_Blunt, value = bonus },
                    new StatModifier { stat = StatDefOf.ArmorRating_Heat, value = bonus }
                } };
            }
            return cache.stage;
        }
        internal static void RefreshExisting(Pawn pawn)
        {
            if (GhostDefinitions.IsGhost(pawn)) GhostArmor.Ensure(pawn);
            else if (pawn?.health?.hediffSet?.hediffs.Any(h => h.def.defName == "AR_QuestArmor") == true)
                GhostDefinitions.EnsureQuestArmor(pawn);
        }
    }

    // Old saves serialize the old Hediff class. Neutralize it even before the
    // pawn's migration runs (including contained and world pawns).
    [HarmonyPatch(typeof(Hediff), "get_CurStage")]
    internal static class DisableLegacyGhostArmor
    {
        private static void Postfix(Hediff __instance, ref HediffStage __result)
        {
            if (__instance.def?.defName != "AR_QuestArmor") return;
            __result = GhostDefinitions.IsGhost(__instance.pawn)
                ? GhostArmor.InactiveLegacyStage : QuestArmorStages.For(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExposeData))]
    internal static class LoadGhostClassArmor
    {
        private static void Postfix(Pawn __instance)
        {
            if (Scribe.mode == LoadSaveMode.PostLoadInit) QuestArmorStages.RefreshExisting(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.SpawnSetup))]
    internal static class SpawnGhostClassArmor
    {
        private static void Postfix(Pawn __instance) { QuestArmorStages.RefreshExisting(__instance); }
    }
}
