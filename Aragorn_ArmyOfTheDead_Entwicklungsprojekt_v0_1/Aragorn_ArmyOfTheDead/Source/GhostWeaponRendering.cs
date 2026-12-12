using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    // One scope per RenderPawnAt invocation, not per tick or frame: a pawn
    // can legitimately be drawn again in the same frame at another location.
    // Nested renders and exceptions restore the previous thread-local scope.
    internal sealed class GhostWeaponDrawScope
    {
        [ThreadStatic] private static GhostWeaponDrawScope current;
        internal readonly Pawn Pawn;
        internal readonly Thing Weapon;
        internal bool DrawRequested;

        private GhostWeaponDrawScope(Pawn pawn)
        {
            Pawn = pawn;
            Weapon = pawn.equipment?.Primary;
        }

        internal static GhostWeaponDrawScope Begin(Pawn pawn)
        {
            var previous = current;
            current = GhostDefinitions.IsGhost(pawn) ? new GhostWeaponDrawScope(pawn) : null;
            return previous;
        }

        internal static void End(GhostWeaponDrawScope previous) => current = previous;

        // Pass unrelated equipment through, including draws outside a pawn
        // render invocation (portraits, item rendering, other mods).
        internal static bool AllowDraw(Thing weapon)
        {
            var scope = current;
            if (scope == null || weapon == null || !ReferenceEquals(weapon, scope.Weapon))
                return true;
            if (GhostDefinitions.IsKing(scope.Pawn) || scope.DrawRequested) return false;
            scope.DrawRequested = true;
            return true;
        }

        internal static bool NeedsFallback(Pawn pawn)
        {
            var scope = current;
            return scope != null && ReferenceEquals(scope.Pawn, pawn) &&
                !scope.DrawRequested && !GhostDefinitions.IsKing(pawn) &&
                pawn.Spawned && !pawn.Dead && !pawn.Position.Fogged(pawn.Map) &&
                scope.Weapon != null && ReferenceEquals(scope.Weapon, pawn.equipment?.Primary) &&
                pawn.CurJob?.def?.neverShowWeapon != true;
        }
    }

    // Do not suppress CarryWeaponOpenly: native and animation-mod poses are
    // preferred whenever they actually call the normal equipment renderer.
    [HarmonyPatch(typeof(PawnRenderUtility), nameof(PawnRenderUtility.DrawEquipmentAiming),
        new Type[] { typeof(Thing), typeof(Vector3), typeof(float) })]
    internal static class DrawGhostWeaponOnce
    {
        [HarmonyPriority(Priority.First)]
        internal static bool Prefix(Thing eq) => GhostWeaponDrawScope.AllowDraw(eq);
    }

    [HarmonyPatch(typeof(PawnRenderer), nameof(PawnRenderer.RenderPawnAt),
        new Type[] { typeof(Vector3), typeof(Rot4?), typeof(bool) })]
    internal static class RenderMissingGhostWeapons
    {
        [HarmonyPriority(Priority.First)]
        internal static void Prefix(PawnRenderer __instance, out GhostWeaponDrawScope __state)
        {
            Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
            __state = GhostWeaponDrawScope.Begin(pawn);
        }

        // After the vanilla draw and ordinary animation postfixes, fill only
        // a genuinely missing weapon (ToolUser render trees can omit it).
        [HarmonyPriority(Priority.Last)]
        internal static void Postfix(PawnRenderer __instance, Vector3 drawLoc,
            Rot4? rotOverride, bool neverAimWeapon)
        {
            Pawn pawn = Traverse.Create(__instance).Field("pawn").GetValue<Pawn>();
            if (!GhostWeaponDrawScope.NeedsFallback(pawn)) return;

            Rot4 facing = rotOverride ?? pawn.Rotation;
            ThingWithComps weapon = pawn.equipment.Primary;
            Vector3 position = drawLoc;
            float aimAngle;

            Stance_Busy stance = pawn.stances?.curStance as Stance_Busy;
            if (!neverAimWeapon && stance != null && !stance.neverAimWeapon && stance.focusTarg.IsValid)
            {
                Vector3 target = stance.focusTarg.HasThing
                    ? stance.focusTarg.Thing.DrawPos
                    : stance.focusTarg.Cell.ToVector3Shifted();
                aimAngle = (target - pawn.DrawPos).MagnitudeHorizontalSquared() > .001f
                    ? (target - pawn.DrawPos).AngleFlat() : 0f;
                position += new Vector3(0f, 0f, .4f).RotatedBy(aimAngle);
            }
            else if (facing == Rot4.East)
            {
                aimAngle = 143f;
                position += new Vector3(.2f, 0f, -.22f);
            }
            else if (facing == Rot4.West)
            {
                aimAngle = 217f;
                position += new Vector3(-.2f, 0f, -.22f);
            }
            else
            {
                aimAngle = 143f;
                position += facing == Rot4.North
                    ? new Vector3(0f, 0f, -.11f)
                    : new Vector3(0f, 0f, -.22f);
            }
            position.y += .0390625f;
            PawnRenderUtility.DrawEquipmentAiming(weapon, position, aimAngle);
        }

        [HarmonyPriority(Priority.Last)]
        internal static Exception Finalizer(GhostWeaponDrawScope __state, Exception __exception)
        {
            GhostWeaponDrawScope.End(__state);
            return __exception;
        }
    }
}
