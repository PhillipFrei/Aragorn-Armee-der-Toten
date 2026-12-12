using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using HarmonyLib;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AragornArmy
{
    // Six mission types, thirteen ghosts. Separate file keeps saved v0.33
    // progression, all weapon rendering and existing quests untouched.
    public sealed partial class AragornGame
    {
        private static readonly int[] TrialBeginnings = { 0, 3, 6, 8, 10, 12 };
        private static readonly int[] TrialEnds = { 3, 6, 8, 10, 12, 13 };
        private bool trialCampaignActive;
        private bool trialSimpleRulesApplied;
        private bool trialPreparationComplete;
        private List<int> trialDefeatedSpiritIndices = new List<int>();
        private List<Pawn> trialGhosts = new List<Pawn>();
        private List<Thing> trialMarkers = new List<Thing>();
        // Objective state, NOT physical destruction. All quest sarcophagi
        // remain spawned and immune to all Thing damage/destruction.
        private List<int> trialActivatedSarcophagi = new List<int>();
        private int trialCurrentDuelGrave = -1;
        private int trialKingPhase;
        private int trialKingPhaseTick;
        private bool trialSarcophagusGuideShown;
        private bool trialCaptainsReadyShown;
        private Pawn trialDuelChampion;
        private Pawn trialDuelEnemy;
        private IntVec3 trialFortCenter = IntVec3.Invalid;
        private IntVec3 trialRingCenter = IntVec3.Invalid;
        private int trialGravesOpened;
        // Stable per-grave IDs permit opening any of the three tombs first.
        // Old v0.35 saves only stored trialGravesOpened (sequential order).
        private List<int> trialOpenedGraveIndices = new List<int>();
        private bool trialGraveGuidanceShown;
        private bool trialGravesReadyShown;
        private int trialDuelVictories;
        private int trialWavesSpawned;
        private int trialNextWaveTick;
        private int trialNextMagicTick;

        private static int ClassNumber(int unlocked)
        {
            for (int i = 0; i < TrialEnds.Length; i++)
                if (unlocked < TrialEnds[i]) return i;
            return 5;
        }
        private static int ClassStart(int unlocked) => TrialBeginnings[ClassNumber(unlocked)];
        private static int ClassEnd(int unlocked) => TrialEnds[ClassNumber(unlocked)];

        private void ExposeCampaignTrial()
        {
            Scribe_Values.Look(ref trialCampaignActive, "arTrialCampaignActive", false);
            Scribe_Values.Look(ref trialSimpleRulesApplied, "arTrialSimpleRulesApplied", false);
            Scribe_Values.Look(ref trialPreparationComplete, "arTrialPreparationComplete", false);
            Scribe_Collections.Look(ref trialDefeatedSpiritIndices, "arTrialDefeatedSpiritIndices", LookMode.Value);
            Scribe_Collections.Look(ref trialGhosts, "arTrialGhosts", LookMode.Reference);
            Scribe_Collections.Look(ref trialMarkers, "arTrialMarkers", LookMode.Reference);
            Scribe_Collections.Look(ref trialActivatedSarcophagi,
                "arTrialActivatedSarcophagi", LookMode.Value);
            Scribe_Values.Look(ref trialCurrentDuelGrave, "arTrialCurrentDuelGrave", -1);
            Scribe_Values.Look(ref trialKingPhase, "arTrialKingPhase", 0);
            Scribe_Values.Look(ref trialKingPhaseTick, "arTrialKingPhaseTick", 0);
            Scribe_Values.Look(ref trialSarcophagusGuideShown, "arTrialSarcophagusGuideShown", false);
            Scribe_Values.Look(ref trialCaptainsReadyShown, "arTrialCaptainsReadyShown", false);
            Scribe_References.Look(ref trialDuelChampion, "arTrialDuelChampion");
            Scribe_References.Look(ref trialDuelEnemy, "arTrialDuelEnemy");
            Scribe_Values.Look(ref trialFortCenter, "arTrialFortCenter", IntVec3.Invalid);
            Scribe_Values.Look(ref trialRingCenter, "arTrialRingCenter", IntVec3.Invalid);
            Scribe_Values.Look(ref trialGravesOpened, "arTrialGravesOpened", 0);
            Scribe_Collections.Look(ref trialOpenedGraveIndices, "arTrialOpenedGraveIndices", LookMode.Value);
            Scribe_Values.Look(ref trialGraveGuidanceShown, "arTrialGraveGuidanceShown", false);
            Scribe_Values.Look(ref trialGravesReadyShown, "arTrialGravesReadyShown", false);
            Scribe_Values.Look(ref trialDuelVictories, "arTrialDuelVictories", 0);
            Scribe_Values.Look(ref trialWavesSpawned, "arTrialWavesSpawned", 0);
            Scribe_Values.Look(ref trialNextWaveTick, "arTrialNextWaveTick", 0);
            Scribe_Values.Look(ref trialNextMagicTick, "arTrialNextMagicTick", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (trialDefeatedSpiritIndices == null) trialDefeatedSpiritIndices = new List<int>();
                if (trialGhosts == null) trialGhosts = new List<Pawn>();
                if (trialMarkers == null) trialMarkers = new List<Thing>();
                if (trialActivatedSarcophagi == null)
                    trialActivatedSarcophagi = new List<int>();
                // Old (v0.36) markers were physically destroyed when broken.
                // Reconstruct that progression once when loading an existing
                // mission, rather than resetting it.
                if (trialCampaignActive && trialIndex >= 0 && ClassNumber(trialIndex) != 0)
                    for (int i = 0; i < trialMarkers.Count; i++)
                        if (trialMarkers[i] == null || trialMarkers[i].Destroyed)
                            if (!trialActivatedSarcophagi.Contains(i))
                                trialActivatedSarcophagi.Add(i);
                if (trialOpenedGraveIndices == null) trialOpenedGraveIndices = new List<int>();
                if (trialCampaignActive && trialIndex >= 0 &&
                    ClassNumber(trialIndex) == 0 && trialOpenedGraveIndices.Count == 0 &&
                    trialGravesOpened > 0)
                {
                    // Save migration: existing completed graves were 0,1,2
                    // because previous releases only permitted that order.
                    for (int i = 0; i < Math.Min(3, trialGravesOpened); i++)
                        trialOpenedGraveIndices.Add(i);
                }
            }
        }

        private void ResetCampaignTrial()
        {
            trialCampaignActive = false;
            trialSimpleRulesApplied = false;
            trialPreparationComplete = false;
            trialDefeatedSpiritIndices.Clear();
            trialGhosts.Clear();
            trialMarkers.Clear();
            if (trialActivatedSarcophagi == null)
                trialActivatedSarcophagi = new List<int>();
            trialActivatedSarcophagi.Clear();
            trialCurrentDuelGrave = -1;
            trialKingPhase = 0;
            trialKingPhaseTick = 0;
            trialSarcophagusGuideShown = false;
            trialCaptainsReadyShown = false;
            trialDuelChampion = null;
            trialDuelEnemy = null;
            trialFortCenter = IntVec3.Invalid;
            trialRingCenter = IntVec3.Invalid;
            trialGravesOpened = 0;
            if (trialOpenedGraveIndices == null) trialOpenedGraveIndices = new List<int>();
            trialOpenedGraveIndices.Clear();
            trialGraveGuidanceShown = false;
            trialGravesReadyShown = false;
            trialDuelVictories = 0;
            trialWavesSpawned = 0;
            trialNextWaveTick = 0;
            trialNextMagicTick = 0;
        }

        private static bool Cleared(IEnumerable<Pawn> pawns) =>
            pawns == null || pawns.All(p => p == null || !p.Spawned || p.Dead || p.Downed);

        private int RemainingMarkers => Enumerable.Range(0, trialMarkers.Count)
            .Count(i => !MarkerActivated(i));

        private bool MarkerActivated(int i) =>
            ClassNumber(trialIndex) == 0
                ? trialOpenedGraveIndices.Contains(i)
                : trialActivatedSarcophagi.Contains(i);

        private IEnumerable<(int index, Thing grave)> SealedSarcophagi()
        {
            for (int i = 0; i < trialMarkers.Count; i++)
            {
                Thing t = trialMarkers[i];
                if (!MarkerActivated(i) && t != null && t.Spawned && !t.Destroyed)
                    yield return (i, t);
            }
        }

        public bool IsQuestSarcophagus(Thing thing) =>
            trialCampaignActive && trialMap != null && thing != null &&
            thing.Map == trialMap && trialMarkers.Contains(thing);

        public string TrialSarcophagusInspect(Thing marker)
        {
            if (!IsQuestSarcophagus(marker)) return null;
            int index = trialMarkers.IndexOf(marker);
            bool opened = MarkerActivated(index);
            return AragornNotificationUI.Accent(AragornText.T(opened
                ? "AR_OathGraves_Opened" : "AR_OathGraves_Sealed"),
                opened ? AragornNotificationUI.Spirit : AragornNotificationUI.Gold)
                + " · " + AragornText.T("AR_OathGraves_Indestructible");
        }

        private void MarkSarcophagusOpened(int index)
        {
            if (index < 0 || index >= trialMarkers.Count ||
                trialActivatedSarcophagi.Contains(index)) return;
            if (ClassNumber(trialIndex) == 0)
            {
                if (!trialOpenedGraveIndices.Contains(index)) trialOpenedGraveIndices.Add(index);
                trialGravesOpened = trialOpenedGraveIndices.Count;
            }
            trialActivatedSarcophagi.Add(index);
            Log.Message("[Aragorn] Trial " + (ClassNumber(trialIndex) + 1) +
                " seal " + (index + 1) + " opened; remaining=" + RemainingMarkers +
                "; spirit=" + (SpiritForSeal(index)?.kindDef?.defName ?? "shared ritual"));
            Thing thing = trialMarkers[index];
            if (thing != null && thing.Spawned)
            {
                FleckMaker.ThrowDustPuffThick(thing.DrawPos, trialMap,
                    2.2f, new Color(.16f, .9f, .75f));
            }
        }

        private Pawn SpawnQuestGhost(int index, IntVec3 spot, Faction hostile)
        {
            Pawn ghost = CreateGhost(index, hostile);
            if (ghost == null) return null;
            IntVec3 cell = CellFinder.RandomClosewalkCellNear(spot, trialMap, 3);
            GenSpawn.Spawn(ghost, cell, trialMap);
            trialGhosts.Add(ghost);
            if (trialBoss == null) trialBoss = ghost;
            return ghost;
        }

        // Gravestones remain the sword quest's objects. The third trial uses
        // Profaned's glowing darklight braziers as genuine ritual seals,
        // with safe fallbacks for older Profaned versions.
        private Thing AddTrialMarker(IntVec3 at, bool fixedPosition = false,
            string preferredDef = null)
        {
            ThingDef stone = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksSlate");
            IntVec3 cell = fixedPosition && at.InBounds(trialMap) && at.Standable(trialMap)
                ? at : CellFinder.RandomClosewalkCellNear(at, trialMap, 2);
            // ONE visual language in every class: solid stone sarcophagi.
            // Their sealing state is persisted in trialActivatedSarcophagi.
            string[] candidates = new [] { "Sarcophagus" };
            foreach (string name in candidates.Distinct())
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                if (def == null) continue;
                try
                {
                    Thing marker = ThingMaker.MakeThing(def,
                        def.MadeFromStuff ? stone : null);
                    GenSpawn.Spawn(marker, cell, trialMap, WipeMode.Vanish);
                    if (marker.Spawned)
                    {
                        trialMarkers.Add(marker);
                        return marker;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning("[Aragorn] Trial marker " + name +
                        " could not be spawned: " + ex.Message);
                }
            }
            Log.Error("[Aragorn] No usable marker for the ritual or trial.");
            return null;
        }

        private void AddDefenders(IntVec3 point, Faction hostile, int baseAmount, string role)
        {
            trialGuards.AddRange(ProfanedEncounterUtility.SpawnThemedGuards(
                trialMap, point, hostile, baseAmount, role));
        }

        private void GuardMission(Faction hostile, bool includeGhosts = true)
        {
            // Existing captains retain their original Lord; each later wave
            // gets its own Lord instead of being re-assigned to a new group.
            var defenders = (includeGhosts ? trialGuards.Concat(trialGhosts) : trialGuards)
                .Where(p => p != null && p.Spawned && !p.Dead).Distinct().ToList();
            if (defenders.Count == 0) return;
            LordMaker.MakeNewLord(hostile,
                new LordJob_DefendPoint(trialFortCenter, wanderRadius: 10f,
                    defendRadius: 40f, isCaravanSendable: false, addFleeToil: false),
                trialMap, defenders);
        }

        private void PopulateClassTrial(Map map)
        {
            if (map == null || trialSite == null || trialSite != map.Parent ||
                trialIndex < 0 || trialMap != null) return;
            Faction hostile = ProfanedEncounterUtility.GetOrCreateFaction();
            if (hostile == null) { Log.Error("[Aragorn] Missing Profaned quest faction."); return; }
            try
            {
                trialMap = map;
                trialCampaignActive = true;
                trialSimpleRulesApplied = true;
                trialPreparationComplete = false;
                trialWavesSpawned = 0;
                trialNextWaveTick = 0;
                trialDefeatedSpiritIndices.Clear();
                trialGhosts.Clear();
                trialGuards.Clear();
                trialMarkers.Clear();
                trialBoss = null;
                int cls = ClassNumber(trialIndex);
                trialFortCenter = AragornTrialStructures.Build(map, cls);
                trialRingCenter = trialFortCenter + new IntVec3(0, 0, 11);
                trialNextMagicTick = Ticks + 480;
                switch (cls)
                {
                    case 0: // Approved 52x32 map: 7 positions x 2 skeletons, 4 elites.
                        // This is the *baseline*. Each Profaned group uses the
                        // existing global quest-danger slider through ScaleCount.
                        trialGuards.AddRange(AragornSwordCryptLayout.SpawnDefenders(map, hostile));
                        for (int i = 0; i < 3; i++)
                            AddTrialMarker(AragornSwordCryptLayout.Grave(map, i),
                                fixedPosition: true);
                        break;
                    case 1: // Three enclosed, fogged archer crypts with
                            // a dedicated firing line and separate guards.
                        for (int i = 0; i < 3; i++)
                        {
                            int laneX = (i - 1) * 20;
                            IntVec3 post = trialFortCenter + new IntVec3(laneX, 0, 9);
                            AddTrialMarker(trialFortCenter + new IntVec3(laneX, 0, 20),
                                fixedPosition: true);
                            List<Pawn> bowmen = ProfanedEncounterUtility.SpawnThemedGuards(
                                trialMap, post, hostile, 9, "archers",
                                AragornCryptInteriors.HoldBehindRow(
                                    trialFortCenter, laneX, 6));
                            trialGuards.AddRange(bowmen);
                            if (bowmen.Count > 0)
                                LordMaker.MakeNewLord(hostile,
                                    new LordJob_DefendPoint(post, wanderRadius: 2f,
                                        defendRadius: 18f, isCaravanSendable: false, addFleeToil: false),
                                    trialMap, bowmen);
                            // The spirit remains in its coffin until its seal is opened.
                        }
                        break;
                    case 2: // True ritual crypt: two guarded side chapels
                            // and a northern sanctum with both bombardiers.
                        trialGuards.AddRange(AragornBombardierCryptLayout.SpawnMages(map, hostile));
                        AddTrialMarker(AragornBombardierCryptLayout.WestShrine(map),
                            fixedPosition: true);
                        AddTrialMarker(AragornBombardierCryptLayout.EastShrine(map),
                            fixedPosition: true);
                        break;
                    case 3: // Two separate fogged ghoul crypts, then the
                            // enclosed 1v1 arena with two indestructible tombs.
                        foreach (int side in new [] { -1, 1 })
                        {
                            IntVec3 chapel = trialFortCenter + new IntVec3(side * 19, 0, -13);
                            List<Pawn> ghoulWardens = ProfanedEncounterUtility.SpawnThemedGuards(
                                trialMap, chapel, hostile, 8, "ghouls");
                            trialGuards.AddRange(ghoulWardens);
                            if (ghoulWardens.Count > 0)
                                LordMaker.MakeNewLord(hostile,
                                    new LordJob_DefendPoint(chapel, wanderRadius: 2.5f,
                                        defendRadius: 17f, isCaravanSendable: false, addFleeToil: false),
                                    trialMap, ghoulWardens);
                        }
                        AddTrialMarker(trialRingCenter + new IntVec3(-3, 0, 0),
                            fixedPosition: true);
                        AddTrialMarker(trialRingCenter + new IntVec3(3, 0, 0),
                            fixedPosition: true);
                        break;
                    case 4: // Three guard waves precede the two captain coffins.
                        AddTrialMarker(trialFortCenter + new IntVec3(-7, 0, 18),
                            fixedPosition: true);
                        AddTrialMarker(trialFortCenter + new IntVec3(7, 0, 18),
                            fixedPosition: true);
                        AddDefenders(trialFortCenter + new IntVec3(0, 0, -13), hostile, 8, "elite");
                        trialWavesSpawned = 1;
                        break;
                    case 5: // Royal guards and three reinforcement waves precede the king.
                        AddDefenders(trialFortCenter + new IntVec3(-9, 0, 5), hostile, 10, "elite");
                        AddDefenders(trialFortCenter + new IntVec3(9, 0, 5), hostile, 10, "elite");
                        AddTrialMarker(trialFortCenter + new IntVec3(0, 0, 11),
                            fixedPosition: true);
                        break;
                }
                // Every quest must have its intended targets; a partial map
                // must never grant free spirits or trap a save in an unwinnable site.
                int expectedGhosts = 0; // Every spirit is created by opening its coffin.
                int[] markerCounts = { 3, 3, 2, 2, 2, 1 };
                int expectedMarkers = markerCounts[cls];
                if (trialGhosts.Count != expectedGhosts ||
                    trialMarkers.Count != expectedMarkers || trialGuards.Count == 0)
                    throw new InvalidOperationException("Incomplete class trial map: class=" + cls +
                        ", ghosts=" + trialGhosts.Count + "/" + expectedGhosts +
                        ", markers=" + trialMarkers.Count + "/" + expectedMarkers +
                        ", defenders=" + trialGuards.Count);
                if (cls != 0 && cls != 1 && cls != 2 && cls != 3) GuardMission(hostile);
                AragornQuestLighting.Trial(map, trialFortCenter, cls,
                    trialMarkers.Where(t => t != null && t.Spawned).Select(t => t.Position));
                // Sword crypt, archer towers and ritual-crypt chambers have
                // separate defenders, so they must keep their own Lords.
                // One encounter report. The opening instructions remain in the native quest book.
                // Keep old save flags so existing save migration remains intact.
                if (cls == 0) trialGraveGuidanceShown = true;
                else trialSarcophagusGuideShown = true;
                Thing target = trialMarkers.FirstOrDefault(t => t != null && t.Spawned);
                AragornNotificationUI.Encounter(AragornText.T("AR_Notify_TrialEncounterTitle"),
                    AragornNotificationUI.Body(AragornText.F("AR_Class_Encounter", cls + 1),
                        AragornNotificationUI.Next(TrialOpeningRequirement)), target, trialQuest);
                Log.Message("[Aragorn] Class trial " + (cls + 1) +
                    "/6: " + trialGhosts.Count + " ghosts, " + trialGuards.Count +
                    " Profaned defenders, " + trialMarkers.Count + " objectives.");
            }
            catch (Exception ex)
            {
                Log.Error("[Aragorn] Failed to populate six-class trial: " + ex);
                // Reset persistent references immediately. A partially generated
                // encounter cannot count as a victory or remain stuck forever.
                QueueTrialRetry(technical: true);
            }
        }

        private int TrialSpiritCount => TrialEnds[ClassNumber(trialIndex)] - TrialBeginnings[ClassNumber(trialIndex)];

        // These conditions gate the coffin command only, never pawn damage.
        private bool TrialGuardsCleared => Cleared(trialGuards) && trialMap != null &&
            !trialMap.mapPawns.AllPawnsSpawned.Any(p => p != null && p.Spawned && !p.Dead && !p.Downed &&
                !GhostDefinitions.IsGhost(p) && p.Faction != Faction.OfPlayer &&
                p.Faction?.def?.defName == "BotchJob_ProfanedFaction");

        private bool TrialHasWaves => ClassNumber(trialIndex) == 4 || ClassNumber(trialIndex) == 5;

        // Already-opened dev12/older coffins keep their progress. A finished
        // preparation never re-locks the remaining coffins after combat begins.
        private bool TrialReadyToOpen => trialPreparationComplete ||
            Enumerable.Range(0, trialMarkers.Count).Any(MarkerActivated) ||
            (TrialGuardsCleared && (!TrialHasWaves || trialWavesSpawned >= 3));

        private string TrialOpeningRequirement => !TrialGuardsCleared
            ? AragornText.T("AR_Trial_ClearAllProfaned")
            : AragornText.F("AR_Trial_WaitForWaves", trialWavesSpawned, 3);

        private void TickTrialPreparation()
        {
            if (TrialReadyToOpen)
            {
                trialPreparationComplete = true;
                return;
            }
            if (!TrialGuardsCleared || !TrialHasWaves) return;
            if (trialNextWaveTick <= 0) trialNextWaveTick = Ticks + 240;
            if (Ticks < trialNextWaveTick) return;
            Faction hostile = ProfanedEncounterUtility.GetOrCreateFaction();
            if (hostile == null) { QueueTrialRetry(technical: true); return; }
            int wave = trialWavesSpawned + 1;
            IntVec3 center = trialFortCenter.IsValid ? trialFortCenter : trialMap.Center;
            // Materialize inside the quest complex, not at its entrances.
            // Prefer distinct, empty floor cells around the interior center.
            List<IntVec3> arrivalCells = GenRadial.RadialCellsAround(center, 8f, true)
                .Where(c => c.InBounds(trialMap) && c.Standable(trialMap) &&
                    c.GetEdifice(trialMap) == null && !c.GetThingList(trialMap).Any(t => t is Pawn))
                .InRandomOrder().ToList();
            trialGuards.Clear();
            trialGuards.AddRange(ProfanedEncounterUtility.SpawnThemedGuards(
                trialMap, center, hostile, 8 + wave * 2, "elite", arrivalCells));
            if (trialGuards.Count == 0) { QueueTrialRetry(technical: true); return; }
            foreach (Pawn guard in trialGuards)
                if (guard != null && guard.Spawned)
                    FleckMaker.ThrowDustPuffThick(guard.DrawPos, trialMap,
                        2.2f, new Color(.16f, .9f, .75f));
            Log.Message("[Aragorn] Trial wave " + wave + " materialized inside the quest complex at " + center);
            trialWavesSpawned = wave;
            trialNextWaveTick = 0;
            GuardMission(hostile, includeGhosts: false);
            AragornNotificationUI.Attack(AragornNotificationUI.Body(
                AragornText.F("AR_Trial_PreparationWave", wave, 3),
                AragornNotificationUI.Section(AragornText.T("AR_Notify_EventStatus"),
                    AragornNotificationUI.Value(AragornText.T("AR_Notify_Enemies"), trialGuards.Count.ToString()))),
                trialGuards[0], trialQuest);
        }

        public IEnumerable<Gizmo> GetClassTrialGizmos(Pawn pawn)
        {
            if (!trialCampaignActive || trialMap == null || pawn == null ||
                pawn.Faction != Faction.OfPlayer || !pawn.Spawned ||
                pawn.Map != trialMap || !pawn.RaceProps.Humanlike || RemainingMarkers == 0) yield break;
            var nearest = SealedSarcophagi().OrderBy(x => x.grave.Position.DistanceTo(pawn.Position)).FirstOrDefault();
            var cmd = new Command_Action {
                defaultLabel = AragornText.F("AR_OathGraves_OpenProgress", trialMarkers.Count - RemainingMarkers, trialMarkers.Count),
                defaultDesc = AragornNotificationUI.Tooltip(AragornText.T("AR_OathGraves_OpenDescription")),
                icon = ContentFinder<Texture2D>.Get("Aragorn/Gizmos/GhostTrial", false),
                action = () => OpenTrialSarcophagus(pawn)
            };
            if (!TrialReadyToOpen)
                cmd.Disable(AragornNotificationUI.Unavailable(TrialOpeningRequirement));
            else if (nearest.grave == null || pawn.Position.DistanceTo(nearest.grave.Position) > 3f)
                cmd.Disable(AragornNotificationUI.Unavailable(AragornText.T("AR_Class_GetCloser")));
            yield return cmd;
        }

        private int TrialSpiritId(Pawn pawn)
        {
            if (pawn == null || pawn.Faction == Faction.OfPlayer ||
                !GhostDefinitions.IsGhost(pawn) || !trialGhosts.Contains(pawn)) return -1;
            return Array.IndexOf(GhostDefinitions.PawnKinds, pawn.kindDef.defName);
        }

        private Pawn SpiritForSeal(int index)
        {
            if (trialIndex < 0 || index < 0 || index >= TrialSpiritCount) return null;
            int cls = ClassNumber(trialIndex);
            int identity = TrialBeginnings[cls] + index;
            Pawn exact = trialGhosts.FirstOrDefault(p => TrialSpiritId(p) == identity);
            if (exact != null) return exact;
            // Pre-numbered legacy PawnKinds had no individual ID. Keep their
            // saved list order only for that old representation.
            string legacy = new[] { "AR_GhostSword", "AR_GhostArcher", "AR_GhostGrenadier",
                "AR_GhostAxe", "AR_GhostCaptain", "AR_GhostKing" }[cls];
            return trialGhosts.Where(p => p != null && p.Faction != Faction.OfPlayer &&
                p.kindDef?.defName == legacy).ElementAtOrDefault(index);
        }

        private bool TryAwakenTrialSpirit(int sealIndex, IntVec3 spot)
        {
            if (sealIndex < 0 || sealIndex >= TrialSpiritCount) return false;
            if (SpiritForSeal(sealIndex) != null || trialDefeatedSpiritIndices.Contains(sealIndex)) return true;
            Faction hostile = ProfanedEncounterUtility.GetOrCreateFaction();
            if (hostile == null) return false;
            try
            {
                Pawn spirit = SpawnQuestGhost(TrialBeginnings[ClassNumber(trialIndex)] + sealIndex, spot, hostile);
                if (spirit == null) return false;
                LordMaker.MakeNewLord(hostile,
                    new LordJob_DefendPoint(spot, wanderRadius: 3f,
                        defendRadius: 14f, isCaravanSendable: false, addFleeToil: false),
                    trialMap, new List<Pawn> { spirit });
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("[Aragorn] Could not awaken spirit for coffin " + (sealIndex + 1) + ": " + ex);
                return false;
            }
        }

        private void OpenTrialSarcophagus(Pawn pawn)
        {
            if (!trialCampaignActive || pawn == null || !pawn.Spawned || pawn.Dead || pawn.Downed ||
                pawn.Map != trialMap || pawn.Faction != Faction.OfPlayer || !pawn.RaceProps.Humanlike) return;
            if (!TrialReadyToOpen) return;
            var target = SealedSarcophagi().OrderBy(x => x.grave.Position.DistanceTo(pawn.Position)).FirstOrDefault();
            if (target.grave == null || pawn.Position.DistanceTo(target.grave.Position) > 3f) return;
            if (!TryAwakenTrialSpirit(target.index, target.grave.Position))
            {
                AragornNotificationUI.Reject(AragornText.T("AR_Notify_AwakeningFailed"), target.grave);
                return;
            }
            trialPreparationComplete = true;
            MarkSarcophagusOpened(target.index);
            AragornNotificationUI.CombatFeedback(AragornText.F("AR_Book_Awakened",
                target.index + 1, trialMarkers.Count, trialMarkers.Count - RemainingMarkers),
                SpiritForSeal(target.index) ?? pawn);
        }

        // Only the coffin itself is protected. No pawn, attacker, wave, duel,
        // seal or king-phase condition is permitted to veto combat damage.
        public string TrialDamageBlockReason(Thing target, Thing attacker) =>
            IsQuestSarcophagus(target) ? "indestructible sarcophagus" : null;

        public bool AllowTrialDamage(Thing target, Thing attacker) =>
            TrialDamageBlockReason(target, attacker) == null;

        private void RecordDefeatedTrialSpirits()
        {
            for (int i = 0; i < TrialSpiritCount; i++)
            {
                Pawn spirit = SpiritForSeal(i);
                if (spirit != null && (spirit.Dead || spirit.Downed) && !trialDefeatedSpiritIndices.Contains(i))
                    trialDefeatedSpiritIndices.Add(i);
            }
        }

        private bool SimpleTrialComplete => RemainingMarkers == 0 &&
            Enumerable.Range(0, TrialSpiritCount).All(i => trialDefeatedSpiritIndices.Contains(i));

        private bool MigrateSimpleTrial()
        {
            if (trialSimpleRulesApplied) return true;
            // Preserve existing buildings and pawn references. Legacy layouts
            // may have fewer/more markers than spirits; normalize only tracking.
            int count = TrialSpiritCount;
            if (trialMarkers.Count > count) trialMarkers.RemoveRange(count, trialMarkers.Count - count);
            IntVec3 center = trialFortCenter.IsValid ? trialFortCenter : trialMap.Center;
            for (int i = 0; i < count; i++)
            {
                if (i < trialMarkers.Count && trialMarkers[i] != null && trialMarkers[i].Spawned && !trialMarkers[i].Destroyed) continue;
                Thing replacement = AddTrialMarker(center + new IntVec3((i - 1) * 5, 0, 0));
                if (replacement == null) return false;
                if (i < trialMarkers.Count - 1)
                {
                    trialMarkers.RemoveAt(trialMarkers.Count - 1);
                    trialMarkers[i] = replacement;
                }
            }
            RecordDefeatedTrialSpirits();
            for (int i = 0; i < count; i++)
            {
                // Already-emerged spirits immediately count as opened coffins.
                if (SpiritForSeal(i) != null || trialDefeatedSpiritIndices.Contains(i)) MarkSarcophagusOpened(i);
                else
                {
                    // An opened marker without a retained pawn must remain
                    // usable, rather than making the new objective impossible.
                    trialActivatedSarcophagi.Remove(i);
                    trialOpenedGraveIndices.Remove(i);
                }
            }
            trialGravesOpened = trialOpenedGraveIndices.Count;
            trialDuelChampion = null;
            trialDuelEnemy = null;
            trialSimpleRulesApplied = true;
            Log.Message("[Aragorn] Existing class trial migrated to open-and-defeat rules.");
            return true;
        }

        private void TickClassTrial()
        {
            if (!trialCampaignActive || trialIndex < 0 || trialMap == null) return;
            if (trialSite == null || !trialSite.HasMap || trialSite.Map != trialMap)
            {
                QueueTrialRetry();
                return;
            }
            if (!MigrateSimpleTrial()) return;
            TickTrialPreparation();
            if (!trialCampaignActive) return; // failed wave creation queued a clean retry
            RecordDefeatedTrialSpirits();
            int cls = ClassNumber(trialIndex);
            bool complete = SimpleTrialComplete;
            if (!complete) return;
            if (trialAragorn == null || !trialAragorn.Spawned ||
                trialAragorn.Dead || trialAragorn.Map != trialMap)
            {
                if (trialQuest != null && !trialQuest.Historical)
                {
                    trialQuest.End(QuestEndOutcome.Fail, sendLetter: false);
                    AragornNotificationUI.Failure(AragornText.T("AR_UI_Failure"),
                        AragornText.T("AR_Notify_TrialHeroAbsent"), trialSite, trialQuest);
                }
                QueueTrialRetry();
                return;
            }
            int previousUnlocked = Unlocked;
            Unlocked = Math.Max(Unlocked, ClassEnd(trialIndex));
            if (trialQuest != null && !trialQuest.Historical)
                trialQuest.End(QuestEndOutcome.Success, sendLetter: false);
            AragornNotificationUI.Success(AragornText.T("AR_UI_ClassSuccess"),
                AragornNotificationUI.Body(AragornText.F("AR_Class_Completed", cls + 1, Unlocked),
                    AragornNotificationUI.Section(AragornText.T("AR_Book_Reward"),
                        AragornNotificationUI.Value(AragornText.T("AR_Book_NewSpirits"),
                            (Unlocked - previousUnlocked).ToString(), AragornNotificationUI.Positive),
                        AragornNotificationUI.Positive),
                    AragornNotificationUI.Next(AragornText.T(Unlocked >= 13 ? "AR_UI_AllTrials" : "AR_UI_NextTrial"))),
                trialAragorn, trialQuest);
            trialBoss = null;
            trialSite = null;
            trialQuest = null;
            trialMap = null;
            trialAragorn = null;
            trialIndex = -1;
            trialGuards.Clear();
            trialAbandonedSinceTick = -1;
            ResetCampaignTrial();
        }
    }

    // Protect quest coffins only; all spirit combat uses normal damage handling.
    [HarmonyPatch(typeof(Thing), nameof(Thing.TakeDamage))]
    internal static class AragornTrialProtectedDamage
    {
        private static bool Prefix(Thing __instance, DamageInfo dinfo,
            ref DamageWorker.DamageResult __result)
        {
            var game = Current.Game?.GetComponent<AragornGame>();
            string reason = game?.TrialDamageBlockReason(__instance, dinfo.Instigator);
            if (reason == null)
            {
                // Remove the exact external aura before the normal damage
                // worker, even if a different nearby pawn has re-applied it.
                if (__instance is Pawn targetPawn)
                    GhostDefinitions.RemoveForeignQuestWard(targetPawn);
                if (__instance is Pawn allowed && GhostDefinitions.IsGhost(allowed))
                    Log.WarningOnce("[Aragorn] Ghost hit passed quest filter: " +
                        allowed.kindDef.defName + " id=" + allowed.thingIDNumber +
                        " damage=" + dinfo.Def?.defName + " amount=" + dinfo.Amount,
                        Gen.HashCombineInt(allowed.thingIDNumber, 392751));
                return true;
            }
            if (__instance is Pawn blocked)
            {
                string diagnostic = "[Aragorn] Quest damage BLOCKED: " +
                    blocked.kindDef?.defName + " id=" + blocked.thingIDNumber +
                    " reason=" + reason + " damage=" + dinfo.Def?.defName +
                    " amount=" + dinfo.Amount;
                if (Prefs.DevMode) Log.Message(diagnostic);
                else Log.WarningOnce(diagnostic, Gen.HashCombineInt(
                    blocked.thingIDNumber, reason.GetHashCode()));
            }
            __result = new DamageWorker.DamageResult();
            return false;
        }
    }

    // A genuine quest sarcophagus is neither an ordinary lootable grave
    // nor a ritual prop: no explosions, fire, melee or direct vanish may
    // delete it while its six-class mission is active.
    [HarmonyPatch(typeof(Thing), nameof(Thing.Destroy))]
    internal static class AragornOathSarcophagusNoDestroy
    {
        private static bool Prefix(Thing __instance) =>
            Current.Game?.GetComponent<AragornGame>()?.IsQuestSarcophagus(__instance) != true;
    }

    // Vanilla-compatible 2D fortifications; no extra multi-floor mod.
    internal static class AragornTrialStructures
    {
        private static void FloorAndClear(Map map, IntVec3 p, bool stoneRoof)
        {
            if (!p.InBounds(map)) return;
            foreach (Thing thing in p.GetThingList(map).ToList())
                if (thing.def.category == ThingCategory.Plant)
                    thing.Destroy(DestroyMode.Vanish);
            TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("ProfanedTileSlate")
                ?? DefDatabase<TerrainDef>.GetNamedSilentFail("FlagstoneSlate");
            if (floor != null && p.Standable(map))
                try { map.terrainGrid.SetTerrain(p, floor); } catch { }
            // Thick rock roof cannot be safely created over an open plain.
            // Use supported constructed roofing for the mountain-themed crypt.
            if (stoneRoof && p.Walkable(map))
                try { map.roofGrid.SetRoof(p, RoofDefOf.RoofConstructed); } catch { }
        }

        private static void Place(Map map, IntVec3 p, string defName)
        {
            if (!p.InBounds(map) || p.GetThingList(map).Any(t => t is Building)) return;
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            ThingDef stone = DefDatabase<ThingDef>.GetNamedSilentFail("BlocksSlate");
            if (def == null) return;
            try
            {
                Thing obj = ThingMaker.MakeThing(def, def.MadeFromStuff ? stone : null);
                GenSpawn.Spawn(obj, p, map, WipeMode.Vanish);
            }
            catch (Exception e)
            {
                Log.WarningOnce("[Aragorn] Trial structure " + defName + ": " + e.Message, 104308);
            }
        }

        private static void OuterFort(Map map, IntVec3 center, int halfWidth,
            int halfHeight, bool roof)
        {
            for (int x = -halfWidth; x <= halfWidth; x++)
            for (int z = -halfHeight; z <= halfHeight; z++)
            {
                IntVec3 cell = center + new IntVec3(x, 0, z);
                FloorAndClear(map, cell, roof && Math.Abs(x) < halfWidth && Math.Abs(z) < halfHeight);
                bool border = Math.Abs(x) == halfWidth || Math.Abs(z) == halfHeight;
                if (!border) continue;
                // South entrance; large flanking corridors remain traversable.
                bool entrance = z == -halfHeight && Math.Abs(x) <= 2;
                if (!entrance) Place(map, cell, "Wall");
                else if (x == 0) Place(map, cell, "Door");
            }
            if (roof)
            {
                // Pillars every ~8 cells support the large covered crypt,
                // while keeping the central x=0 corridor clear.
                for (int x = -16; x <= 16; x += 8)
                for (int z = -16; z <= 16; z += 8)
                {
                    if (x == 0)
                    {
                        Place(map, center + new IntVec3(-2, 0, z), "Wall");
                        Place(map, center + new IntVec3(2, 0, z), "Wall");
                    }
                    else
                        Place(map, center + new IntVec3(x, 0, z), "Wall");
                }
            }
        }

        public static IntVec3 Build(Map map, int cls)
        {
            // PREPARE THE ENTIRE AREA before placing a single wall.
            // Random mountains, natural roofs, pre-existing structures and
            // water used to silently suppress parts of every quest building.
            // All three builders now start on verified, fully empty, flat
            // buildable ground. The sword crypt deliberately rebuilds its
            // artificial cave-rock perimeter after this preparation.
            if (cls == 0)
            {
                AragornTrialSitePreparation.ClearFootprint(map, map.Center,
                    AragornSwordCryptLayout.Width, AragornSwordCryptLayout.Height,
                    footprint: AragornSwordCryptLayout.PreparationMask(map),
                    terrainFootprint: AragornSwordCryptLayout.TerrainMask(map));
                IntVec3 crypt = AragornSwordCryptLayout.Build(map);
                AragornCryptInteriors.RefreshDiscoverableRooms(map);
                return crypt;
            }
            if (cls == 2)
            {
                AragornTrialSitePreparation.ClearFootprint(map, map.Center,
                    AragornBombardierCryptLayout.Width, AragornBombardierCryptLayout.Height);
                IntVec3 crypt = AragornBombardierCryptLayout.Build(map);
                AragornCryptInteriors.RefreshDiscoverableRooms(map);
                return crypt;
            }
            // All standard class crypts are now 71 x 55 cells (previously
            // 49 x 39). Keep the original mission map IDs and progression.
            IntVec3 c = CellFinder.RandomClosewalkCellNear(map.Center, map, 18);
            AragornTrialSitePreparation.ClearFootprint(map, c, 71, 55);
            OuterFort(map, c, 35, 27, false);
            ThingDef wallDef = DefDatabase<ThingDef>.GetNamedSilentFail("Wall");
            ThingDef doorDef = DefDatabase<ThingDef>.GetNamedSilentFail("Door");
            for (int x = -35; x <= 35; x++)
            for (int z = -27; z <= 27; z++)
            {
                bool border = Math.Abs(x) == 35 || Math.Abs(z) == 27;
                if (!border) continue;
                bool entrance = z == -27 && Math.Abs(x) <= 2;
                if (entrance && x != 0) continue;
                AragornTrialSitePreparation.RequireBuilding(
                    map, c + new IntVec3(x, 0, z),
                    entrance ? doorDef : wallDef);
            }
            switch (cls)
            {
                case 1:
                    AragornCryptInteriors.ArcherFortress(map, c);
                    break;
                case 3:
                    AragornCryptInteriors.AxeTemple(map, c);
                    break;
                case 4:
                    AragornCryptInteriors.CaptainFortress(map, c);
                    break;
                case 5:
                    AragornCryptInteriors.KingSanctuary(map, c);
                    break;
            }
            AragornCryptInteriors.RefreshDiscoverableRooms(map);
            return c;
        }
    }
}
