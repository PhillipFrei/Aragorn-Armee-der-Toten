using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AragornArmy
{
    internal static class GhostAccuracyRules
    {
        internal const float MeleeChance = .95f;
        internal const float RangedChance = .99f;

        internal static float PawnStat(Pawn pawn, string statName, float original)
        {
            if (!GhostDefinitions.IsGhost(pawn)) return original;
            switch (statName)
            {
                case "MeleeHitChance": return MeleeChance;
                // Vanilla exponentiates the per-cell accuracy by distance.
                // Keep it neutral and use .99 for every distance factor.
                case "ShootingAccuracyPawn": return 1f;
                case "ShootingAccuracyFactor_Touch":
                case "ShootingAccuracyFactor_Short":
                case "ShootingAccuracyFactor_Medium":
                case "ShootingAccuracyFactor_Long": return RangedChance;
                default: return original;
            }
        }

        internal static float ShooterFactor(Thing caster, float original) =>
            GhostDefinitions.IsGhost(caster as Pawn) ? RangedChance : original;

        internal static float WeaponFactor(Thing equipment, float original) =>
            GhostDefinitions.IsGhost(GhostAttackDamage.EquipmentOwner(equipment)) ? 1f : original;

        internal static float ForcedMissFactor(Pawn caster, float original) =>
            GhostDefinitions.IsGhost(caster) ? 0f : original;
    }

    // Finalize the actual pawn stat as well as the value used by combat/DPS
    // readouts. No modifications to shared RaceDefs or skills of other pawns.
    [HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValue),
        new Type[] { typeof(StatRequest), typeof(bool) })]
    internal static class GhostAccuracyStats
    {
        internal static void Postfix(StatRequest req, StatDef ___stat, ref float __result)
        {
            __result = GhostAccuracyRules.PawnStat(req.Thing as Pawn, ___stat?.defName, __result);
        }
    }

    // Independent of range. Keep vanilla target-size, weather, smoke,
    // darkness, cover, line-of-sight and projectile collision handling.
    [HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitFactorFromShooter))]
    internal static class GhostShooterAccuracy
    {
        internal static void Postfix(Thing caster, ref float __result) =>
            __result = GhostAccuracyRules.ShooterFactor(caster, __result);
    }

    [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.GetHitChanceFactor))]
    internal static class GhostWeaponAccuracy
    {
        internal static void Postfix(Thing equipment, ref float __result) =>
            __result = GhostAccuracyRules.WeaponFactor(equipment, __result);
    }

    // Grenades and the captain's explosive attack take the forced-miss
    // branch BEFORE the normal hit report. Skip that separate scatter roll
    // for a ghost only, then let the ordinary 99% aim roll decide the shot.
    // The explosion radius, target validation and friendly-fire rules stay.
    [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.GetForceMissFactorFor))]
    internal static class GhostForcedScatter
    {
        internal static void Postfix(Pawn caster, ref float __result) =>
            __result = GhostAccuracyRules.ForcedMissFactor(caster, __result);
    }

    // The native readout normally prints the shared Def scatter radius,
    // not the effective per-attacker factor. Correct only the returned
    // value-type report so its text matches the ghost's actual shot.
    [HarmonyPatch(typeof(ShotReport), nameof(ShotReport.HitReportFor))]
    internal static class GhostAccuracyReport
    {
        private static readonly FieldInfo ForcedMissRadius =
            AccessTools.Field(typeof(ShotReport), "forcedMissRadius");

        internal static void Postfix(Thing caster, ref ShotReport __result)
        {
            if (!GhostDefinitions.IsGhost(caster as Pawn)) return;
            if (ForcedMissRadius == null || ForcedMissRadius.FieldType != typeof(float))
            {
                Log.WarningOnce("[Aragorn] Ghost accuracy report: scatter field unavailable.", 392763);
                return;
            }
            // Boxing deliberately edits a copy of the struct, never a Def.
            object boxed = __result;
            ForcedMissRadius.SetValue(boxed, 0f);
            __result = (ShotReport)boxed;
        }
    }
}
