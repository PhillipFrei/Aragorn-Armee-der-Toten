using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace AragornArmy
{
    internal static class AragornAppearance
    {
        internal sealed class State { public State() { } public bool initialized; }
        internal static readonly ConditionalWeakTable<Pawn, State> States = new ConditionalWeakTable<Pawn, State>();

        internal static void Ensure(Pawn pawn, bool fresh)
        {
            if (!GhostDefinitions.IsAragorn(pawn) || pawn.story == null) return;
            State state = States.GetOrCreateValue(pawn);
            if (state.initialized) return;
            if (fresh)
            {
                pawn.gender = Gender.Male;
                pawn.story.bodyType = BodyTypeDefOf.Male;
                HeadTypeDef head = DefDatabase<HeadTypeDef>.GetNamedSilentFail("Male_AverageNormal");
                if (head != null) pawn.story.headType = head;
                pawn.story.skinColorOverride = new Color(.72f, .57f, .43f);
                pawn.story.HairColor = new Color(.12f, .09f, .07f);
                if (pawn.style != null) pawn.style.beardDef = BeardDefOf.NoBeard;
            }
            // Migrate only the previous standard hair. Player-selected styles stay.
            if (fresh || (pawn.story.hairDef?.defName == "Long" &&
                pawn.story.HairColor == new Color(.12f, .09f, .07f)))
            {
                HairDef hair = DefDatabase<HairDef>.GetNamedSilentFail("Flowy")
                    ?? DefDatabase<HairDef>.GetNamedSilentFail("Long");
                if (hair != null) pawn.story.hairDef = hair;
                else Log.WarningOnce("[Aragorn] Neither verified long Core hairstyle is available.", 683124);
            }
            // Old Crusader armor has no provenance marker: preserve it instead of
            // guessing whether the player equipped it. No equipment is destroyed.
            WearIfCompatible(pawn, "BotchJob_DivineOrderTunic");
            WearIfCompatible(pawn, "BotchJob_DivineOrderBreeches");
            state.initialized = true;
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        }

        private static void WearIfCompatible(Pawn pawn, string name)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            if (def == null)
            {
                Log.Warning("[Aragorn] Clothing definition unavailable: " + name);
                return;
            }
            if (pawn.apparel == null || pawn.apparel.WornApparel.Any(a => a.def == def)) return;
            if (pawn.apparel.WornApparel.Any(a => !ApparelUtility.CanWearTogether(a.def, def, pawn.RaceProps.body))) return;
            ThingDef stuff = null;
            if (def.MadeFromStuff)
            {
                stuff = DefDatabase<ThingDef>.AllDefsListForReading
                    .Where(d => d.stuffProps?.categories != null && def.stuffCategories != null &&
                        d.stuffProps.categories.Any(c => def.stuffCategories.Contains(c)))
                    .OrderBy(d => d == ThingDefOf.Cloth ? 0 : 1).ThenBy(d => d.defName).FirstOrDefault();
                if (stuff == null) { Log.Warning("[Aragorn] No allowed fabric/leather for " + name); return; }
            }
            Apparel apparel = ThingMaker.MakeThing(def, stuff) as Apparel;
            if (apparel != null) pawn.apparel.Wear(apparel, dropReplacedApparel: false);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.ExposeData))]
    internal static class SaveAragornAppearance
    {
        private static void Postfix(Pawn __instance)
        {
            if (!GhostDefinitions.IsAragorn(__instance)) return;
            AragornAppearance.State state = AragornAppearance.States.GetOrCreateValue(__instance);
            Scribe_Values.Look(ref state.initialized, "arAppearanceDev23", false);
        }
    }
}
