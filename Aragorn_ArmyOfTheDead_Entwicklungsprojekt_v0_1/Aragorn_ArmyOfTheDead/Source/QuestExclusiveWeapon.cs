using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // Do not change any other item's native generation rules.
    [HarmonyPatch(typeof(ThingSetMakerUtility), nameof(ThingSetMakerUtility.CanGenerate), new[] { typeof(ThingDef) })]
    internal static class ExcludeAndurilFromRandomDefinitions
    {
        private static bool Prefix(ThingDef __0, ref bool __result)
        {
            if (__0?.defName != "AR_Anduril") return true;
            __result = false;
            return false;
        }
    }

    // Final safeguard for fixed or modded entries in native item-set generators.
    // The forge/restore path directly calls ThingMaker.MakeThing and never this generator.
    [HarmonyPatch(typeof(ThingSetMaker), nameof(ThingSetMaker.Generate), new[] { typeof(ThingSetMakerParams) })]
    internal static class ExcludeAndurilFromGeneratedItemSets
    {
        private static void Postfix(List<Thing> __result)
        {
            if (__result == null) return;
            for (int i = __result.Count - 1; i >= 0; i--)
            {
                Thing thing = __result[i];
                if (thing?.def?.defName != "AR_Anduril") continue;
                __result.RemoveAt(i);
                if (!thing.Destroyed) thing.Destroy(DestroyMode.Vanish);
            }
        }
    }
}
