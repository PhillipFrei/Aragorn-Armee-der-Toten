using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AragornArmy
{
    // Persistent once-per-save late-story Mechanoid quest.
    public sealed class AragornMechQuestGame : GameComponent
    {
        private Quest quest;
        private Site site;
        private List<Pawn> defenders = new List<Pawn>();
        private bool completed;
        private bool mapPopulated;
        private bool fortressBuilt;
        private int nextPopulateRetryTick;
        private int lastPulseTick = -1000000;
        private int savedCount;
        private float frozenThreatPoints;
        private int frozenCap = -1; // absent in pre-dev30 saves
        private int frozenMinimumCount = -1; // absent in pre-AP6 saves
        private int abandonedSinceTick = -1;

        public AragornMechQuestGame(Game game) { }
        public bool Completed => completed;
        public int CooldownRemaining => Math.Max(0, lastPulseTick + 3600 - Find.TickManager.TicksGame);

        public override void ExposeData()
        {
            Scribe_References.Look(ref quest, "arMechQuest");
            Scribe_References.Look(ref site, "arMechSite");
            Scribe_Collections.Look(ref defenders, "arMechDefenders", LookMode.Reference);
            Scribe_Values.Look(ref completed, "arMechCompleted", false);
            Scribe_Values.Look(ref mapPopulated, "arMechMapPopulated", false);
            Scribe_Values.Look(ref fortressBuilt, "arMechFortressBuilt", false);
            Scribe_Values.Look(ref nextPopulateRetryTick, "arMechNextPopulateRetryTick", 0);
            Scribe_Values.Look(ref lastPulseTick, "arMechLastPulse", -1000000);
            Scribe_Values.Look(ref savedCount, "arMechEnemyCount", 0);
            Scribe_Values.Look(ref frozenThreatPoints, "arMechThreatPoints", 0f);
            Scribe_Values.Look(ref frozenMinimumCount, "arMechMinimumCount", -1);
            Scribe_Values.Look(ref frozenCap, "arMechEnemyCap", -1);
            Scribe_Values.Look(ref abandonedSinceTick, "arMechAbandonedSince", -1);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && defenders == null)
                defenders = new List<Pawn>();
        }

        private void FreezeFortressThreat()
        {
            frozenThreatPoints = MechFortressThreat.Points(AragornThreat.Points(2.5f));
            frozenMinimumCount = MechFortressThreat.MinimumCount(AragornThreat.Danger);
            frozenCap = AragornThreat.EnemyCap();
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            // Upgrade only old, unvisited sites. Existing battles and partially
            // generated maps retain their original roster and point budget.
            if (site == null || site.Destroyed ||
                !MechFortressThreat.CanUpgrade(completed, site.HasMap, mapPopulated,
                    fortressBuilt, savedCount, defenders.Any(p => p != null), frozenCap))
                return;
            FreezeFortressThreat();
            foreach (SitePart part in site.parts)
                if (part?.def?.defName == "AR_MechSilenceFortress" && part.parms != null)
                    part.parms.threatPoints = frozenThreatPoints;
            Log.Message("[Aragorn] Upgraded unvisited mech fortress: " +
                frozenThreatPoints + " points; minimum " + frozenMinimumCount + " defenders.");
        }

        public override void GameComponentUpdate()
        {
            if (Current.ProgramState != ProgramState.Playing || completed ||
                Find.QuestManager == null || Find.TickManager == null) return;
            if (Current.Game?.GetComponent<AragornGame>()?.Unlocked < 13) return;
            if (quest != null && quest.Historical)
            {
                ResetFailedQuest();
                return;
            }
            if (quest == null)
            {
                quest = Find.QuestManager.QuestsListForReading.FirstOrDefault(q =>
                    q != null && !q.Historical && q.root != null &&
                    q.root.defName == "AR_MechSilenceQuest");
                if (quest == null) Offer();
            }
            if (quest != null && quest.State == QuestState.Ongoing && site == null)
                CreateSite();
        }

        public override void GameComponentTick()
        {
            if (completed || Find.TickManager.TicksGame % 60 != 0) return;
            if (!mapPopulated)
            {
                if (quest != null && quest.State == QuestState.Ongoing && site != null && site.HasMap &&
                    Find.TickManager.TicksGame >= nextPopulateRetryTick)
                    PopulateMap(site.Map);
                return;
            }
            int now = Find.TickManager.TicksGame;
            bool absent = site == null || !site.HasMap ||
                !AragornThreat.HasPlayerPawns(site.Map);
            if (absent)
            {
                if (abandonedSinceTick < 0) abandonedSinceTick = now;
                else if (now - abandonedSinceTick >= 1200)
                    ResetFailedQuest();
                return;
            }
            abandonedSinceTick = -1;
            if (defenders.Any(p => p != null && p.Spawned && !p.Dead && !p.Downed))
                return;
            // The mission is a battle, not an exploit to auto-complete without
            // visiting the site or killing the actual defenders.
            if (savedCount <= 0) return;
            completed = true;
            if (quest != null && !quest.Historical)
                quest.End(QuestEndOutcome.Success, sendLetter: false);
            AragornNotificationUI.Success(
                AragornText.T("AR_Mech_WinTitle"),
                AragornText.T("AR_Mech_WinBody"), site, quest);
            Log.Message("[Aragorn] Mechanoid quest completed; Machine Silence unlocked.");
        }

        internal bool ChronicleOnMap(Map map) => map != null && !completed &&
            site != null && site.HasMap && site.Map == map;

        internal ChronicleStatus Chronicle()
        {
            var s = ChronicleStatus.For(quest, site, completed, AragornText.T("AR_UI_Mech"));
            if (s == null) return null;
            s.Brief = AragornText.T("AR_Mech_QuestDesc");
            s.Reward = AragornText.F("AR_Book_RewardMech", (AragornMod.Config?.empDamage ?? 100f).ToString("0"));
            if (!s.Ready) return s;
            if (!mapPopulated)
            {
                s.Next = AragornText.T("AR_UI_Preparing");
                return s;
            }
            int remaining = ChronicleStatus.Active(defenders);
            s.Body = ChronicleStatus.Step(AragornText.T("AR_Book_ClearMechs"), remaining == 0 && savedCount > 0,
                AragornNotificationUI.Value(AragornText.T("AR_Book_RemainingEnemies"), remaining.ToString()));
            s.Next = remaining > 0 ? AragornText.T("AR_UI_MechHint") : AragornText.T("AR_Book_MechWait");
            s.Focus = defenders.FirstOrDefault(p => p != null && p.Spawned && !p.Dead && !p.Downed);
            return s;
        }

        private void ResetFailedQuest()
        {
            if (completed) return;
            Quest previousQuest = quest;
            Site previousSite = site;
            bool report = previousQuest != null && !previousQuest.Historical;
            if (quest != null && !quest.Historical)
                quest.End(QuestEndOutcome.Fail, sendLetter: false);
            quest = null;
            site = null;
            defenders.Clear();
            mapPopulated = false;
            fortressBuilt = false;
            nextPopulateRetryTick = 0;
            savedCount = 0;
            frozenThreatPoints = 0f;
            frozenMinimumCount = -1;
            frozenCap = -1;
            abandonedSinceTick = -1;
            if (report)
                AragornNotificationUI.Failure(AragornText.T("AR_UI_Failure"),
                    AragornNotificationUI.Body(AragornText.T("AR_Notify_MechAbortIntro"),
                        AragornNotificationUI.Next(AragornText.T("AR_Notify_RetryOffer"))),
                    previousSite, previousQuest);
            Log.Message("[Aragorn] Mech quest site abandoned or cancelled; reoffering.");
        }

        private void Offer()
        {
            QuestScriptDef root = DefDatabase<QuestScriptDef>.GetNamedSilentFail("AR_MechSilenceQuest");
            if (root == null) { Log.ErrorOnce("[Aragorn] Missing mech quest def.", 988208); return; }
            quest = Quest.MakeRaw();
            quest.root = root;
            quest.name = AragornText.T("AR_Mech_QuestTitle");
            quest.description = AragornText.T("AR_Mech_QuestDesc");
            quest.acceptanceExpireTick = -1;
            quest.SetNotYetAccepted();
            quest.AddPart(new QuestPart_AragornRescueTarget());
            Find.QuestManager.Add(quest);
            AragornNotificationUI.Offer(quest);
        }

        private void CreateSite()
        {
            SitePartDef part = DefDatabase<SitePartDef>.GetNamedSilentFail("AR_MechSilenceFortress");
            Faction faction = Faction.OfMechanoids;
            if (part == null || faction == null || faction.deactivated) return;
            if (!TileFinder.TryFindNewSiteTile(out PlanetTile tile, minDist: 5, maxDist: 22)
                && !TileFinder.TryFindNewSiteTile(out tile, minDist: 2, maxDist: 35)) return;
            try
            {
                FreezeFortressThreat();
                site = SiteMaker.MakeSite(part, tile, faction,
                    ifHostileThenMustRemainHostile: false,
                    threatPoints: frozenThreatPoints);
                if (site == null) return;
                site.customLabel = AragornText.T("AR_Mech_Site");
                Find.WorldObjects.Add(site);
                QuestPart_AragornRescueTarget link =
                    quest.GetFirstPartOfType<QuestPart_AragornRescueTarget>();
                if (link != null) link.site = site;
                AragornNotificationUI.Accepted(quest, site);
            }
            catch (Exception e) { Log.Error("[Aragorn] Mech fortress creation: " + e); }
        }

        public void PopulateMap(Map map)
        {
            if (map == null || site == null || map.Parent != site || mapPopulated) return;
            nextPopulateRetryTick = Find.TickManager.TicksGame + 600;
            Faction faction = Faction.OfMechanoids;
            if (faction == null || faction.deactivated) return;
            try
            {
                // Ruined fortified compound with one central stronghold.
                IntVec3 center = map.Center;
                // Old partially populated saves may already have tracked defenders.
                // Never rebuild or duplicate a battle that has actually begun.
                if (defenders.Any(p => p != null && (p.Dead || (p.Spawned && p.Map == map))))
                {
                    savedCount = Math.Max(savedCount, defenders.Count(p => p != null));
                    fortressBuilt = true;
                    mapPopulated = true;
                    return;
                }
                if (!fortressBuilt)
                {
                    center = AragornMechFortBuilder.Build(map, map.Center, faction);
                    fortressBuilt = true;
                }
                // The old budget remains in already visited legacy saves.
                float budget = frozenThreatPoints > 0 ? frozenThreatPoints : AragornThreat.Points(2.5f);
                int existingHostiles = AragornThreat.CountAliveQuestHostiles(map, faction);
                int capacity = MechFortressThreat.Capacity(existingHostiles, frozenMinimumCount, frozenCap < 0 ? 100 : frozenCap);
                int minimum = Math.Min(capacity, Math.Max(0, frozenMinimumCount));

                int generated = MechFortressThreat.Fill<Pawn>(budget, minimum, capacity,
                    points => PawnGroupMakerUtility.GeneratePawns(new PawnGroupMakerParms {
                        faction = faction,
                        groupKind = PawnGroupKindDefOf.Combat,
                        points = points,
                        tile = map.Tile
                    }, warnOnZeroResults: false),
                    mech => TrySpawnDefender(mech, map, center, faction),
                    DiscardUnusedMech,
                    ex => Log.Warning("[Aragorn] Mech group generation: " + ex.Message));
                if (generated < minimum)
                    Log.Warning("[Aragorn] Mech fortress generated " + generated +
                        " of " + minimum + " requested defenders; check faction options and spawn space.");
                if (defenders.Count == 0)
                {
                    // A modded disabled faction/group maker is not a quest victory.
                    Log.Error("[Aragorn] Mech fortress spawned no combat pawns; quest stays open.");
                    return;
                }
                savedCount = defenders.Count;
                mapPopulated = true;
                Log.Message("[Aragorn] Mech fortress defenders: " + savedCount +
                    " (budget " + budget + ", minimum " + minimum +
                    ", cap " + capacity + ", existing hostiles " + existingHostiles + ").");
                LordMaker.MakeNewLord(faction,
                    new LordJob_DefendPoint(center, wanderRadius: 12f,
                        defendRadius: 35f, isCaravanSendable: false, addFleeToil: false),
                    map, defenders);
                AragornQuestLighting.Mech(map, center);
                AragornNotificationUI.Encounter(AragornText.T("AR_Notify_MechEncounterTitle"),
                    AragornText.F("AR_Mech_Encounter", defenders.Count), defenders[0], quest);
            }
            catch (Exception ex) { Log.Error("[Aragorn] Mech fortress map failed: " + ex); }
        }

        private bool TrySpawnDefender(Pawn mech, Map map, IntVec3 center, Faction faction)
        {
            if (mech == null || mech.Destroyed || mech.Dead || mech.Downed ||
                mech.Spawned || mech.Faction != faction || !mech.RaceProps.IsMechanoid)
                return false;
            try
            {
                // A 100-mech group needs distinct free cells. Never overwrite
                // a defender already standing at the destination.
                if (!GenRadial.RadialCellsAround(center, 18f, true)
                    .Where(c => c.InBounds(map) && c.Standable(map) &&
                        !c.GetThingList(map).Any(t => t is Pawn))
                    .TryRandomElement(out IntVec3 spot))
                    return false;
                GenSpawn.Spawn(mech, spot, map);
            }
            catch (Exception ex)
            {
                Log.Warning("[Aragorn] Mech spawn: " + ex.Message);
            }
            // Some external spawn hooks throw after successfully spawning.
            // Count that pawn once instead of discarding it or replacing it.
            if (!mech.Spawned || mech.Map != map) return false;
            if (!defenders.Contains(mech)) defenders.Add(mech);
            return true;
        }

        private static void DiscardUnusedMech(Pawn mech)
        {
            // Generated but unplaced pawns must not accumulate in the world.
            // Do not discard existing world pawns returned by a foreign maker.
            if (mech != null && !mech.Spawned && !mech.Destroyed &&
                !mech.Discarded && !Find.WorldPawns.Contains(mech))
                Find.WorldPawns.PassToWorld(mech, PawnDiscardDecideMode.Discard);
        }

        public void DevUnlock(Pawn hero)
        {
            if (!Prefs.DevMode || (completed && quest != null && quest.Historical)) return;
            // Ensure the last story quest appears as truly completed in the
            // quest history, even when Dev completes everything before the
            // post-13 quest has ever been offered.
            if (quest == null)
            {
                quest = Find.QuestManager?.QuestsListForReading.FirstOrDefault(q =>
                    q != null && !q.Historical && q.root != null &&
                    q.root.defName == "AR_MechSilenceQuest");
                if (quest == null && Find.QuestManager != null) Offer();
            }
            if (quest == null)
            {
                Log.Error("[Aragorn] Dev unlock: mech quest could not be created.");
                return;
            }
            completed = true;
            lastPulseTick = -1000000;
            if (!quest.Historical)
            {
                if (quest.State == QuestState.NotYetAccepted) quest.Accept(hero);
                quest.End(QuestEndOutcome.Success, sendLetter: false);
            }
        }

        public void DevResetCooldown()
        {
            if (Prefs.DevMode) lastPulseTick = -1000000;
        }

        public void TargetPulse(Pawn aragorn)
        {
            if (!completed || !GhostDefinitions.IsAragorn(aragorn) ||
                aragorn.Map == null || !aragorn.Spawned || aragorn.Downed) return;
            if (CooldownRemaining > 0)
            {
                AragornGame.Reject(AragornAbilityUI.CooldownReason(CooldownRemaining));
                return;
            }
            var parms = new TargetingParameters {
                canTargetLocations = true, canTargetPawns = true,
                canTargetBuildings = false,
                validator = target => target.IsValid && aragorn.Spawned &&
                    target.Map == aragorn.Map &&
                    target.Cell.DistanceTo(aragorn.Position) <= 30f
            };
            Find.Targeter.BeginTargeting(parms, target =>
            {
                if (!target.IsValid || !aragorn.Spawned || aragorn.Map == null ||
                    !target.Cell.InBounds(aragorn.Map) ||
                    target.Cell.DistanceTo(aragorn.Position) > 30f) return;
                lastPulseTick = Find.TickManager.TicksGame;
                int targeted = 0, newlyStunned = 0, stillStunned = 0, damaged = 0;
                float actualDamage = 0f;
                foreach (Pawn p in aragorn.Map.mapPawns.AllPawnsSpawned.ToList())
                {
                    if (p == null || !p.Spawned || p.Dead || !p.RaceProps.IsMechanoid
                        || !p.HostileTo(aragorn) ||
                        p.Position.DistanceTo(target.Cell) > 6f) continue;
                    if (p.stances?.stunner == null) continue;
                    // EMP stuns the machine and inflicts the player's configured injury damage.
                    // Burn is used for the electrical injury; vanilla EMP
                    // itself primarily stuns and is not reliable HP damage.
                    targeted++;
                    bool wasStunned = p.stances.stunner.Stunned;
                    p.stances.stunner.StunFor(600, aragorn);
                    // Observe the state immediately after StunFor. Do not claim
                    // a full duration, a successful refresh, or a new stun if
                    // the target was already stunned before this cast.
                    if (p.stances.stunner.Stunned)
                    {
                        if (wasStunned) stillStunned++;
                        else newlyStunned++;
                    }
                    DamageInfo electricHit = new DamageInfo(DamageDefOf.Burn,
                        AragornMod.Config?.empDamage ?? 100f, 0f, -1f, aragorn);
                    electricHit.SetIgnoreArmor(true);
                    DamageWorker.DamageResult result = p.TakeDamage(electricHit);
                    if (result != null && result.totalDamageDealt > 0f)
                    {
                        damaged++;
                        actualDamage += result.totalDamageDealt;
                    }
                    if (p.Spawned && !p.Dead)
                        FleckMaker.ThrowLightningGlow(p.DrawPos, p.Map, 2.5f);
                }
                FleckMaker.ThrowLightningGlow(target.Cell.ToVector3Shifted(), aragorn.Map, 2.5f);
                AragornNotificationUI.Feedback(AragornText.F("AR_Ability_EmpResult",
                    targeted, newlyStunned, stillStunned, damaged, actualDamage.ToString("0.0")),
                    aragorn);
            }, target =>
            {
                if (!aragorn.Spawned) return;
                GenDraw.DrawRadiusRing(aragorn.Position, 30f);
                if (target.IsValid && target.Cell.DistanceTo(aragorn.Position) <= 30f)
                    GenDraw.DrawRadiusRing(target.Cell, 6f);
            }, target => target.IsValid && aragorn.Spawned &&
                target.Cell.InBounds(aragorn.Map) &&
                target.Cell.DistanceTo(aragorn.Position) <= 30f, aragorn);
        }
    }


    // Build an actual steel-and-concrete fortress, not a recycled Profaned crypt.
    public static class AragornMechFortBuilder
    {
        public static IntVec3 Build(Map map, IntVec3 near, Faction owner)
        {
            ThingDef wall = DefDatabase<ThingDef>.GetNamedSilentFail("Wall");
            ThingDef door = DefDatabase<ThingDef>.GetNamedSilentFail("Door");
            ThingDef steel = ThingDefOf.Steel;
            TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("Concrete");
            IntVec3 center = map.Center;
            if (wall == null || door == null || steel == null || floor == null)
                throw new InvalidOperationException("[Aragorn] Missing mech fortress building defs.");
            AragornTrialSitePreparation.ClearFootprint(map, center, 27, 23);
            // Large reinforced rectangular keep, four entrances, hard cover.
            const int rx = 13, rz = 11;
            for (int x = -rx; x <= rx; x++)
            for (int z = -rz; z <= rz; z++)
            {
                IntVec3 c = center + new IntVec3(x, 0, z);
                if (!c.InBounds(map)) continue;
                try
                {
                    foreach (Thing t in c.GetThingList(map).ToList())
                        if (t.def.category == ThingCategory.Plant)
                            t.Destroy(DestroyMode.Vanish);
                    if (floor != null && c.Walkable(map))
                        map.terrainGrid.SetTerrain(c, floor);
                    bool perimeter = Math.Abs(x) == rx || Math.Abs(z) == rz;
                    bool interiorBarricade = (Math.Abs(x) == 6 && (Math.Abs(z) == 4 || Math.Abs(z) == 5))
                        || (Math.Abs(z) == 6 && (Math.Abs(x) == 4 || Math.Abs(x) == 5));
                    if (!perimeter && !interiorBarricade) continue;
                    bool gate = perimeter && ((x == 0 && Math.Abs(z) == rz)
                        || (z == 0 && Math.Abs(x) == rx));
                    if (c.GetThingList(map).Any(t => t is Building)) continue;
                    Thing structure = ThingMaker.MakeThing(gate ? door : wall, steel);
                    GenSpawn.Spawn(structure, c, map, WipeMode.Vanish);
                    if (owner != null && structure.def.CanHaveFaction)
                        structure.SetFaction(owner);
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("[Aragorn] Mech fortress block at " + c, ex);
                }
            }
            for (int x = -rx; x <= rx; x++)
            for (int z = -rz; z <= rz; z++)
            {
                if (Math.Abs(x) != rx && Math.Abs(z) != rz) continue;
                bool gate = (x == 0 && Math.Abs(z) == rz) ||
                            (z == 0 && Math.Abs(x) == rx);
                AragornTrialSitePreparation.RequireBuilding(map,
                    center + new IntVec3(x, 0, z), gate ? door : wall);
            }
            AragornCryptInteriors.RoofRoom(map, center, -rx, -rz, rx, rz);
            AragornCryptInteriors.RefreshDiscoverableRooms(map);
            Log.Message("[Aragorn] Steel mechanoid stronghold generated at " + center);
            return center;
        }
    }

    public sealed class SitePartWorker_AragornMechSilence : SitePartWorker
    {
        public override void PostMapGenerate(Map map)
        {
            base.PostMapGenerate(map);
            Current.Game?.GetComponent<AragornMechQuestGame>()?.PopulateMap(map);
        }
    }
}
