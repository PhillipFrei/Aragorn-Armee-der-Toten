using System;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // One scoped multiplier for regular attacks, before target armor.
    // No shared weapon/projectile Def modifications and no TakeDamage patch:
    // the independent king lightning and Aragorn's other abilities stay unchanged.
    internal static class GhostAttackDamage
    {
        internal const int Multiplier = 3;
        [ThreadStatic] private static int armorQueryDepth;
        [ThreadStatic] private static int projectileQueryDepth;

        internal static Pawn EquipmentOwner(Thing equipment) =>
            (equipment?.ParentHolder as Pawn_EquipmentTracker)?.pawn;

        internal static float Melee(float amount, Pawn attacker, Thing equipment) =>
            armorQueryDepth == 0 && GhostDefinitions.IsGhost(attacker ?? EquipmentOwner(equipment))
                ? amount * Multiplier : amount;

        internal static int Scale(int amount) => amount <= 0 ? amount :
            (int)Math.Min(int.MaxValue, (long)amount * Multiplier);

        internal static int DisplayProjectile(int amount, Thing weapon) =>
            projectileQueryDepth == 0 && GhostDefinitions.IsGhost(EquipmentOwner(weapon))
                ? Scale(amount) : amount;

        internal static void EnterArmorQuery() => armorQueryDepth++;
        internal static void ExitArmorQuery() => armorQueryDepth--;
        internal static void EnterProjectileQuery() => projectileQueryDepth++;
        internal static void ExitProjectileQuery() => projectileQueryDepth--;

        // A launched grenade may detonate after the ghost has vanished. Store
        // the attacker classification independently of live equipment and save it.
        private sealed class ShotMarker { }
        private static readonly ConditionalWeakTable<Projectile, ShotMarker> GhostShots =
            new ConditionalWeakTable<Projectile, ShotMarker>();

        internal static void SetGhostShot(Projectile shot, bool value)
        {
            if (value) GhostShots.GetValue(shot, _ => new ShotMarker());
            else GhostShots.Remove(shot);
        }

        internal static bool IsGhostShot(Projectile shot) =>
            GhostShots.TryGetValue(shot, out _) || GhostDefinitions.IsGhost(shot.Launcher as Pawn);

        internal static void ExposeShot(Projectile shot)
        {
            bool ghostShot = IsGhostShot(shot);
            Scribe_Values.Look(ref ghostShot, "arGhostAttackDamage", false);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
                SetGhostShot(shot, ghostShot);
        }
    }

    // Both the pawn combat statistics and the melee verb use this real-Thing
    // overload. Do not patch the abstract ThingDef overload (shared weapons).
    [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.AdjustedMeleeDamageAmount),
        new Type[] { typeof(Tool), typeof(Pawn), typeof(Thing), typeof(HediffComp_VerbGiver) })]
    internal static class GhostMeleeDamage
    {
        internal static void Postfix(Pawn attacker, Thing equipment, ref float __result)
        {
            __result = GhostAttackDamage.Melee(__result, attacker, equipment);
        }
    }

    // Vanilla derives unspecified melee penetration from damage. Run that
    // calculation with the original amount, without undoing other mods' values.
    [HarmonyPatch(typeof(VerbProperties), nameof(VerbProperties.AdjustedArmorPenetration),
        new Type[] { typeof(Tool), typeof(Pawn), typeof(Thing), typeof(HediffComp_VerbGiver) })]
    internal static class PreserveGhostMeleePenetration
    {
        internal static void Prefix() => GhostAttackDamage.EnterArmorQuery();
        internal static Exception Finalizer(Exception __exception)
        {
            GhostAttackDamage.ExitArmorQuery();
            return __exception;
        }
    }

    [HarmonyPatch(typeof(Projectile), nameof(Projectile.Launch),
        new Type[] { typeof(Thing), typeof(Vector3), typeof(LocalTargetInfo), typeof(LocalTargetInfo),
            typeof(ProjectileHitFlags), typeof(bool), typeof(Thing), typeof(ThingDef) })]
    internal static class RememberGhostProjectile
    {
        internal static void Postfix(Projectile __instance, Thing launcher) =>
            GhostAttackDamage.SetGhostShot(__instance, GhostDefinitions.IsGhost(launcher as Pawn));
    }

    [HarmonyPatch(typeof(Projectile), nameof(Projectile.ExposeData))]
    internal static class SaveGhostProjectile
    {
        internal static void Postfix(Projectile __instance) => GhostAttackDamage.ExposeShot(__instance);
    }

    // Bullet.Impact and Projectile_Explosive.Explode both read DamageAmount.
    // The explosion receives an already scaled amount; no second multiplier
    // is applied in the explosion or in the target's damage worker.
    [HarmonyPatch(typeof(Projectile), "get_DamageAmount")]
    internal static class GhostProjectileDamage
    {
        internal static void Prefix() => GhostAttackDamage.EnterProjectileQuery();
        internal static void Postfix(Projectile __instance, ref int __result)
        {
            if (GhostAttackDamage.IsGhostShot(__instance))
                __result = GhostAttackDamage.Scale(__result);
        }
        internal static Exception Finalizer(Exception __exception)
        {
            GhostAttackDamage.ExitProjectileQuery();
            return __exception;
        }
    }

    // Show the actual held weapon's scaled projectile damage in its info
    // window, but never multiply a shared Def or scale again inside a shot.
    [HarmonyPatch(typeof(ProjectileProperties), nameof(ProjectileProperties.GetDamageAmount),
        new Type[] { typeof(Thing), typeof(StringBuilder) })]
    internal static class GhostProjectileDisplay
    {
        internal static void Postfix(Thing weapon, StringBuilder explanation, ref int __result)
        {
            int original = __result;
            __result = GhostAttackDamage.DisplayProjectile(__result, weapon);
            if (__result != original) explanation?.AppendLine("Aragorn ×3");
        }
    }
}
