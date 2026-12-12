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

        // The XML stage table has one inactive stage and 31 positions per
        // distinct base armor value. Stage order is a serialization contract.
        public static int StageIndex(string kind, bool enabled, float multiplier)
        {
            if (!enabled) return 0;
            int group;
            switch ((int)BasePercent(kind))
            {
                case 450: group = 0; break;
                case 512: group = 1; break;
                case 555: group = 2; break;
                case 575: group = 3; break;
                case 600: group = 4; break;
                default: return 0;
            }
            int step = (int)Math.Round(NormalizeMultiplier(multiplier) * 20f) - 10;
            return 1 + group * 31 + step;
        }

        public static int CurrentStageIndex(Pawn pawn) =>
            StageIndex(pawn?.kindDef?.defName, AragornMod.Config?.ghostArmorEnabled != false,
                AragornMod.Config?.ghostArmorMultiplier ?? 1f);
    }

    // Keep the serialized class and marker for older saves. All offsets are
    // real Def stages, not transient stages unknown to native stat processing.
    // Resolve live settings for tooltips and stat reads, including off-map pawns.
    // Ensure synchronizes native severity-based stage selection on load/spawn
    // and after settings changes. No damage interception or foreign wear reset.
    public sealed class Hediff_GhostClassArmor : HediffWithComps
    {
        public override HediffStage CurStage
        {
            get
            {
                int index = GhostArmorRules.CurrentStageIndex(pawn);
                if (def?.stages != null && index < def.stages.Count)
                    return def.stages[index];
                Log.ErrorOnce("[Aragorn] Ghost class armor stage table missing or invalid.", 392762);
                return base.CurStage;
            }
        }
    }

    internal static class GhostArmor
    {
        internal static readonly HediffStage InactiveLegacyStage = new HediffStage();
        internal static void Ensure(Pawn pawn)
        {
            if (!GhostDefinitions.IsGhost(pawn) || pawn.Dead || pawn.Destroyed ||
                pawn.health?.hediffSet == null) return;
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("AR_GhostClassArmor");
            if (def == null) { Log.ErrorOnce("[Aragorn] Missing AR_GhostClassArmor.", 392761); return; }
            var effects = pawn.health.hediffSet.hediffs;
            foreach (Hediff old in effects.Where(h => h.def.defName == "AR_QuestArmor").ToList())
                pawn.health.RemoveHediff(old);
            var own = effects.Where(h => h.def == def).ToList();
            foreach (Hediff duplicate in own.Skip(1)) pawn.health.RemoveHediff(duplicate);
            // Severity encodes the stage ordinal, NOT damage or health.
            // Old saves had severity 1; migrate both old and new markers here.
            float severity = GhostArmorRules.CurrentStageIndex(pawn) + 1;
            if (own.Count == 0)
            {
                Hediff effect = HediffMaker.MakeHediff(def, pawn);
                effect.Severity = severity;
                pawn.health.AddHediff(effect);
            }
            else if (own[0].Severity != severity)
                own[0].Severity = severity;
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
