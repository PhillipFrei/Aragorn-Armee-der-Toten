using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace AragornArmy
{
    // Single, persistent story mission after Aragorn's rescue.
    // Divine Order smith does the forging; Aragorn only needs to remain near the forge.
    public sealed partial class AragornForgeGame : GameComponent
    {
        public const int ForgeTicksRequired = 15000; // 6 in-game hours of guard duty (7 waves).
        private Quest quest;
        private Site site;
        private Pawn smith;
        private Thing forge;
        private Pawn aragorn;
        private bool completed;
        private bool offeredLetter;
        private bool built;
        private bool forgeExteriorVerified;
        private int forgeExteriorRetryTick;
        private bool provisionalAndurilRemoved;
        private int progress;
        private int waves;
        private int siegeStartTick = -1;
        private int nextWaveTick = -1;
        private int retryTick;
        private int lastPropertyPenaltyTick = -999999;
        private int abandonedSinceTick = -1;
        private const int WaveIntervalTicks = 2143; // ~51.4 in-game minutes, 1/7 shorter than 2500
        private const int TotalWaves = 7;

        public AragornForgeGame(Game game) { }

        // The real quest and the development shortcut use exactly one
        // reward routine, so they cannot diverge in weapon type or texture.
        public static bool EquipCompletedAnduril(Pawn hero, string source)
        {
            if (hero == null || !GhostDefinitions.IsAragorn(hero)) return false;
            GhostDefinitions.SetFixedWeapon(hero, "AR_Anduril");
            ThingWithComps equipped = hero.equipment?.Primary;
            if (!GhostDefinitions.HasAnduril(hero) || equipped == null)
            {
                Log.Error("[Aragorn] " + source + ": forged Anduril could not be equipped.");
                return false;
            }
            if (Prefs.DevMode)
            {
                string texture = equipped.def.graphicData?.texPath ?? "(none)";
                Log.Message("[Aragorn] Forged Anduril [" + source + "] def=" +
                    equipped.def.defName + " tex=" + texture +
                    " label=" + equipped.LabelCap +
                    " equipmentCount=" + hero.equipment.AllEquipmentListForReading.Count);
            }
            if (hero.Drawer?.renderer != null)
                hero.Drawer.renderer.SetAllGraphicsDirty();
            return true;
        }

        public void DevCompleteForTesting(Pawn hero)
        {
            if (!Prefs.DevMode || hero == null) return;
            if (!EquipCompletedAnduril(hero, "DEV All Quests"))
                throw new InvalidOperationException(AragornText.T("AR_Dev_AndurilFailed"));
            completed = true;
            progress = ForgeTicksRequired;
            waves = TotalWaves;
            if (quest != null && !quest.Historical)
            {
                if (quest.State == QuestState.NotYetAccepted)
                    quest.Accept(hero);
                quest.End(QuestEndOutcome.Success, sendLetter: false);
            }
            Log.Message("[Aragorn] Dev completed Divine Order forging quest.");
        }
        public bool Completed => completed;
        public int ProgressPercent => Mathf.Clamp(Mathf.FloorToInt(progress * 100f / ForgeTicksRequired), 0, 100);
        public Thing ForgeBuilding => forge;
        public bool IsForgeMap(Map map) => site != null && site.HasMap && site.Map == map && forge != null;
        public bool ShowForgeProgress(Map map) =>
            map != null && IsForgeMap(map) && built && !completed &&
            quest != null && quest.State == QuestState.Ongoing;
        public string ForgeProgressLabel =>
            AragornText.F("AR_Forge_Progress", ProgressPercent, waves,
                AragornText.T(progress >= ForgeTicksRequired ? "AR_Notify_ForgeAwaitReward" :
                    IsForgingNow() ? "AR_Forge_Running" : "AR_Forge_Paused"));
        // Same live counters as the full tooltip; no new state.
        internal string ForgeHudLabel(bool detailed) =>
            AragornText.F(detailed ? "AR_Forge_HudNear" : "AR_Forge_HudFar", ProgressPercent, waves);
        public float ForgeProgressFraction => Mathf.Clamp01(progress / (float)ForgeTicksRequired);
        private IntVec3 SmithStandCell =>
            forge == null ? IntVec3.Invalid : forge.Position + new IntVec3(0, 0, -2);
        private IntVec3 AragornStandCell =>
            forge == null ? IntVec3.Invalid : forge.Position + new IntVec3(0, 0, -5);
        internal bool ChronicleOnMap(Map map) => map != null && !completed &&
            site != null && site.HasMap && site.Map == map;

        internal ChronicleStatus Chronicle()
        {
            var s = ChronicleStatus.For(quest, site, completed, AragornText.T("AR_UI_Forge"));
            if (s == null) return null;
            s.Brief = AragornText.T("AR_Forge_Description");
            s.Reward = AragornText.T("AR_Book_RewardForge");
            if (!s.Ready) return s;
            if (!built || forge == null)
            {
                s.Next = AragornText.T("AR_UI_Preparing");
                return s;
            }
            s.Focus = forge;
            bool done = progress >= ForgeTicksRequired;
            s.Body = AragornNotificationUI.Body(
                ChronicleStatus.Step(AragornText.T("AR_Book_ForgeWork"), done,
                    AragornNotificationUI.Value(AragornText.T("AR_Notify_Forging"), ProgressPercent + "%") + "\n" +
                    AragornNotificationUI.Value(AragornText.T("AR_Book_WorkRemaining"),
                        AragornText.F("AR_Book_Hours", (Math.Max(0, ForgeTicksRequired - progress) / 2500f).ToString("0.0")))),
                ChronicleStatus.Count(AragornText.T("AR_Book_WavesTriggered"), waves, TotalWaves),
                ChronicleStatus.Step(AragornText.T("AR_Book_ReceiveBlade"), false));
            s.Next = done ? AragornText.T("AR_Notify_ForgeAwaitReward") :
                IsForgingNow() ? AragornText.T("AR_Book_KeepGuard") : ForgePauseHint();
            return s;
        }

        // Mirrors the existing work predicate; presentation only.
        private string ForgePauseHint()
        {
            if (forge == null || !forge.Spawned || smith == null || smith.Dead ||
                smith.Destroyed || !smith.Spawned || smith.Map != forge.Map)
                return AragornText.T("AR_Book_ForgeUnavailable");
            if (smith.Downed) return AragornText.T("AR_Book_SmithDown");
            if (aragorn == null || aragorn.Dead || !aragorn.Spawned || aragorn.Map != forge.Map)
                return AragornText.T("AR_Book_HeroAtForge");
            if (aragorn.Downed) return AragornText.T("AR_Book_HeroDown");
            if (aragorn.jobs?.curJob?.def != DefDatabase<JobDef>.GetNamedSilentFail("AR_WaitForAnduril") ||
                aragorn.Position.DistanceTo(AragornStandCell) > 1.5f)
                return AragornText.T("AR_UI_ForgeHint");
            return AragornText.T("AR_Book_SmithAtPost");
        }

        private bool IsForgingNow()
        {
            if (forge == null || !forge.Spawned || smith == null || smith.Dead ||
                smith.Downed || !smith.Spawned || aragorn == null ||
                aragorn.Dead || aragorn.Downed || !aragorn.Spawned ||
                aragorn.Map != forge.Map || smith.Map != forge.Map) return false;
            JobDef guardJob = DefDatabase<JobDef>.GetNamedSilentFail("AR_WaitForAnduril");
            JobDef smithJob = DefDatabase<JobDef>.GetNamedSilentFail("AR_SmithAnduril");
            return aragorn.jobs?.curJob?.def == guardJob &&
                smith.jobs?.curJob?.def == smithJob &&
                aragorn.Position.DistanceTo(AragornStandCell) <= 1.5f &&
                smith.Position.DistanceTo(SmithStandCell) <= 1.5f;
        }

        public override void ExposeData()
        {
            ExposeDefenders();
            Scribe_References.Look(ref quest, "arForgeQuest");
            Scribe_References.Look(ref site, "arForgeSite");
            Scribe_References.Look(ref smith, "arForgeSmith");
            Scribe_References.Look(ref forge, "arForgeBench");
            Scribe_References.Look(ref aragorn, "arForgeAragorn");
            Scribe_Values.Look(ref completed, "arForgeCompleted");
            Scribe_Values.Look(ref offeredLetter, "arForgeLetter");
            Scribe_Values.Look(ref built, "arForgeBuilt");
            Scribe_Values.Look(ref forgeExteriorVerified, "arForgeExteriorVerified", false);
            Scribe_Values.Look(ref provisionalAndurilRemoved, "arForgeProvisionalSwordRemoved");
            Scribe_Values.Look(ref progress, "arForgeProgress");
            Scribe_Values.Look(ref waves, "arForgeWaves");
            Scribe_Values.Look(ref siegeStartTick, "arForgeSiegeStartTick", -1);
            Scribe_Values.Look(ref nextWaveTick, "arForgeNextWaveTick", -1);
            Scribe_Values.Look(ref retryTick, "arForgeRetry");
            Scribe_Values.Look(ref lastPropertyPenaltyTick, "arForgePropertyPenaltyTick", -999999);
            Scribe_Values.Look(ref abandonedSinceTick, "arForgeAbandonedSince", -1);
        }

        // Development-only convenience: rerun v0.13 without needing a save
        // from before the previously completed v0.12 smithing quest.
        public string RestartForTesting()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.QuestManager == null)
                return AragornText.T("AR_Dev_LoadSave");
            if (!completed)
                return AragornText.T("AR_Dev_ForgeNotComplete");
            completed = false;
            quest = null;
            site = null;
            smith = null;
            forge = null;
            aragorn = null;
            offeredLetter = false;
            built = false;
            forgeExteriorVerified = false;
            forgeExteriorRetryTick = 0;
            defenderSlots = new List<ForgeDefenderSlot>();
            defendersInitialized = false;
            defenderRetryTick = 0;
            provisionalAndurilRemoved = false;
            progress = 0;
            waves = 0;
            siegeStartTick = -1;
            nextWaveTick = -1;
            lastPropertyPenaltyTick = -999999;
            retryTick = Find.TickManager.TicksGame;
            Log.Message("[Aragorn] Forge quest reset for development testing.");
            return AragornText.T("AR_Dev_ForgeRetryOffered");
        }

        private static Pawn FindSavedAragorn()
        {
            if (Find.Maps == null) return null;
            foreach (Map map in Find.Maps)
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                    if (pawn.Faction == Faction.OfPlayer && GhostDefinitions.IsAragorn(pawn) && !pawn.Dead)
                        return pawn;
            return null;
        }

        public override void GameComponentUpdate()
        {
            if (Current.ProgramState != ProgramState.Playing || Find.QuestManager == null || completed) return;
            if (Find.TickManager.TicksGame < retryTick) return;
            if (quest != null && quest.Historical && !completed)
            {
                FailForge(AragornText.T("AR_Forge_QuestCancelled"));
                return;
            }
            if (quest == null)
            {
                QuestScriptDef root = DefDatabase<QuestScriptDef>.GetNamedSilentFail("AR_ReforgeAndurilQuest");
                if (root == null) return;
                quest = Find.QuestManager.QuestsListForReading.FirstOrDefault(q => q != null
                    && q.root == root && !q.Historical);
                if (quest == null)
                {
                    Pawn hero = FindSavedAragorn();
                    if (hero != null) OfferForgeQuest(hero, root);
                }
            }
            if (quest != null && quest.State == QuestState.NotYetAccepted && !offeredLetter)
            {
                AragornNotificationUI.Offer(quest);
                offeredLetter = true;
            }
        }

        private void OfferForgeQuest(Pawn hero, QuestScriptDef root)
        {
            // Do not remove existing v0.11 Anduril until the player actually accepts
            // the new quest. This avoids changing saved pawns merely on mod load.
            Quest q = Quest.MakeRaw();
            q.root = root;
            q.name = AragornText.T("AR_Forge_Title");
            q.description = AragornText.T("AR_Forge_Description");
            q.acceptanceExpireTick = -1;
            q.SetNotYetAccepted();
            q.hidden = false;
            q.hiddenInUI = false;
            q.dismissed = false;
            q.AddPart(new QuestPart_AragornRescueTarget());
            Find.QuestManager.Add(q);
            quest = q;
            offeredLetter = false;
            Log.Message("[Aragorn] Anduril reforging quest offered after rescue.");
        }

        public override void GameComponentTick()
        {
            if (Find.TickManager.TicksGame % 60 != 0 || quest == null || completed) return;
            if (quest.State != QuestState.Ongoing) return;
            // Migrate only attackers belonging to this quest's own siege lord.
            if (site != null && site.HasMap && Find.TickManager.TicksGame % 600 == 0)
                foreach (Pawn attacker in site.Map.mapPawns.AllPawnsSpawned)
                    if (attacker.Faction != Faction.OfPlayer &&
                        attacker.Faction?.def?.defName == "BotchJob_ProfanedFaction" &&
                        attacker.GetLord()?.LordJob is LordJob_AragornSiegeNoRetreat)
                        GhostDefinitions.EnsureQuestArmor(attacker);
            if (built)
            {
                bool absent = site == null || !site.HasMap ||
                    !AragornThreat.HasPlayerPawns(site.Map);
                int nowTick = Find.TickManager.TicksGame;
                if (!absent) abandonedSinceTick = -1;
                else if (abandonedSinceTick < 0) abandonedSinceTick = nowTick;
                else if (nowTick - abandonedSinceTick >= 1200)
                {
                    FailForge(AragornText.T("AR_Forge_Abandoned"));
                    return;
                }
            }
            // Older test versions gave Anduril immediately. Once this quest is
            // accepted, replace that provisional reward with the reforged sword.
            if (!provisionalAndurilRemoved)
            {
                Pawn hero = FindSavedAragorn();
                if (hero != null && hero.equipment?.Primary?.def?.defName == "AR_Anduril")
                    hero.equipment.DestroyAllEquipment();
                provisionalAndurilRemoved = true;
            }

            if (site == null && Find.TickManager.TicksGame >= retryTick)
            {
                CreateForgeSite();
                return;
            }
            // The original forge builder could place a few golden floors,
            // fail before the workbench/smith spawned, and NEVER retry
            // because the site already existed. Rebuild such partial sites
            // in place, rather than leaving a blank map forever.
            if (site != null && site.HasMap && !built &&
                Find.TickManager.TicksGame >= retryTick)
            {
                retryTick = Find.TickManager.TicksGame + 600;
                Log.Warning("[Aragorn] Empty/incomplete forge map detected; " +
                    "retrying forge and smith generation.");
                PopulateForgeMap(site.Map);
                return;
            }
            if (site == null || !site.HasMap || !built) return;
            VerifyForgeExteriorAfterGeneration(site.Map);
            EnsureForgeDefenders(site.Map);
            if (smith == null || smith.Dead || smith.Destroyed || forge == null || forge.Destroyed)
            {
                FailForge(AragornText.T("AR_Smith_Died"));
                return;
            }
            int now = Find.TickManager.TicksGame;
            if (aragorn == null || aragorn.Dead || aragorn.Destroyed)
            {
                aragorn = FindSavedAragorn();
                if (aragorn == null) return; // waiting for the player to arrive with Aragorn
            }
            if (!aragorn.Spawned || aragorn.Map != site.Map) return;
            if (smith.Downed || aragorn.Downed) return;
            // Keep the Divine Order smith working at the actual vanilla bench.
            // Unlike Aragorn, this NPC may have zero crafting skill.
            JobDef smithJob = DefDatabase<JobDef>.GetNamedSilentFail("AR_SmithAnduril");
            if (smithJob != null && smith.jobs != null &&
                smith.jobs.curJob?.def != smithJob)
            {
                try
                {
                    smith.jobs.StartJob(JobMaker.MakeJob(smithJob, forge, SmithStandCell),
                        JobCondition.InterruptForced);
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[Aragorn] Smith work animation job failed: " +
                        ex.Message, 190734);
                }
            }

            // Both smith and Aragorn must physically hold their posts AND
            // execute their dedicated jobs. A forced retreat freezes everything.
            // WAVE TIMING IS BASED ON FORGING PROGRESS, not world time.
            // Thus waves cannot stack while the ritual is interrupted.
            if (!IsForgingNow()) return;
            if (siegeStartTick < 0)
            {
                siegeStartTick = now;
                // The first actual attack wave supplies the single attack report.
            }
            while (waves < TotalWaves && progress >= waves * WaveIntervalTicks)
                SpawnWave();
            progress += 60;
            if (progress % 360 == 0)
                FleckMaker.ThrowDustPuffThick(forge.DrawPos, site.Map, 1.2f,
                    new Color(1f, .68f, .20f));
            if (progress >= ForgeTicksRequired)
            {
                CompleteForge();
            }
        }

        private void CreateForgeSite()
        {
            retryTick = Find.TickManager.TicksGame + 2500;
            SitePartDef part = DefDatabase<SitePartDef>.GetNamedSilentFail("AR_AndurilForgeSite");
            Faction divine = GetOrCreateDivineQuestFaction();
            if (part == null || divine == null)
            {
                Log.ErrorOnce("[Aragorn] Missing forge SitePartDef or Divine Order faction.", 87623100);
                return;
            }
            if (!TileFinder.TryFindNewSiteTile(out PlanetTile tile, minDist: 4, maxDist: 20)
                && !TileFinder.TryFindNewSiteTile(out tile, minDist: 2, maxDist: 35))
                return;
            try
            {
                Site found = SiteMaker.MakeSite(part, tile, divine,
                    ifHostileThenMustRemainHostile: false,
                    threatPoints: AragornThreat.Points(1.75f));
                found.customLabel = AragornText.T("AR_Forge_Site");
                Find.WorldObjects.Add(found);
                site = found;
                QuestPart_AragornRescueTarget target = quest.GetFirstPartOfType<QuestPart_AragornRescueTarget>();
                if (target != null) target.site = found;
                AragornNotificationUI.Accepted(quest, found);
                Log.Message("[Aragorn] Anduril forge world site placed: " + tile);
            }
            catch (Exception ex) { Log.Error("[Aragorn] Could not create forge site: " + ex); }
        }

        // A dedicated hidden Divine Order escort faction keeps smith NPCs neutral
        // without changing diplomacy with the actual Divine Order faction in the world.
        private static Faction GetOrCreateDivineQuestFaction()
        {
            if (Find.FactionManager == null) return null;
            FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("BotchJob_DivineOrderFaction");
            if (def == null) return null;
            Faction existing = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(
                f => f != null && f.def == def && f.Hidden && f.Name == "Divine Order - Aragorn Forge");
            if (existing != null) return existing;
            try
            {
                Faction fac = FactionGenerator.NewGeneratedFaction(
                    new FactionGeneratorParms(def, hidden: true));
                fac.Name = "Divine Order - Aragorn Forge";
                Find.FactionManager.Add(fac);
                FactionRelation rel = new FactionRelation(Faction.OfPlayer, FactionRelationKind.Neutral)
                { baseGoodwill = 0 };
                fac.SetRelation(rel);
                fac.RelationWith(Faction.OfPlayer).baseGoodwill = 0;
                Faction.OfPlayer.RelationWith(fac).baseGoodwill = 0;
                Faction profaned = ProfanedEncounterUtility.GetOrCreateFaction();
                if (profaned != null)
                {
                    fac.SetRelation(new FactionRelation(profaned, FactionRelationKind.Hostile)
                        { baseGoodwill = -100 });
                    fac.RelationWith(profaned).baseGoodwill = -100;
                    profaned.RelationWith(fac).baseGoodwill = -100;
                }
                return fac;
            }
            catch (Exception ex)
            {
                Log.Error("[Aragorn] Could not initialize Divine Order quest faction: " + ex);
                return null;
            }
        }

        public void PopulateForgeMap(Map map)
        {
            if (site == null || map == null || map.Parent != site || built) return;
            try
            {
                Log.Message("[Aragorn] Forge map stage 1: clearing terrain " +
                    "and generating the golden hall.");
                try
                {
                    if (forge == null || !forge.Spawned || forge.Map != map)
                        forge = AndurilForgeBuilder.Build(map, map.Center, site.Faction);
                    if (forge == null || !forge.Spawned)
                        throw new InvalidOperationException(
                            "Forge workbench not created in generated golden hall.");
                }
                catch (Exception layoutEx) when (!(layoutEx is AragornTrialSitePreparation.ProtectedClearanceException))
                {
                    // The fallback is intentionally small and independent of
                    // the large footprint/roof system. The smith and Anduril
                    // quest are more important than a decorative golden hall.
                    Log.Error("[Aragorn] Main forge hall failed; switching " +
                        "to safe smithy layout: " + layoutEx);
                    forge = AndurilForgeBuilder.BuildRecoverySmithy(
                        map, site.Faction);
                }
                // Champion receives the original Divine Order plate armor and open
                // plate helmet by default, much tougher than a commoner.
                PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("BotchJob_DivineOrderChampion");
                if (kind == null)
                    throw new InvalidOperationException(
                        "Divine Order Champion PawnKind missing; cannot spawn smith.");
                Faction divine = site.Faction;
                // Do not duplicate the neutral smith if a previous partial
                // build already spawned him before throwing an exception.
                if (smith == null || !smith.Spawned || smith.Map != map ||
                    smith.Dead)
                {
                    smith = PawnGenerator.GeneratePawn(kind, divine);
                    smith.Name = new NameSingle(AragornText.T("AR_Forge_SmithName"));
                }
                IntVec3 smithCell = SmithStandCell;
                if (!smithCell.InBounds(map) || !smithCell.Standable(map))
                    throw new InvalidOperationException(
                        "Fixed smith workstation cell obstructed: " + smithCell);
                if (!smith.Spawned)
                    GenSpawn.Spawn(smith, smithCell, map);
                smith.Rotation = Rot4.North;
                // The Divine Order blacksmith is a neutral quest NPC, never a colonist.
                // He can still be attacked or killed by invading Profaned.
                JobDef smithJob = DefDatabase<JobDef>.GetNamedSilentFail("AR_SmithAnduril");
                if (smithJob != null && smith.jobs != null)
                    smith.jobs.StartJob(JobMaker.MakeJob(smithJob, forge, SmithStandCell),
                        JobCondition.InterruptForced);
                // Initial cleanup before the garrison spawns. The first
                // game tick repeats this after any late map-generation steps.
                ForgeExteriorLayout.RepairOpenRoofAndFog(map);
                built = true;
                forgeExteriorVerified = false;
                EnsureForgeDefenders(map);
                AragornQuestLighting.Forge(map, SmithStandCell, AragornStandCell,
                    defenderSlots.Where(s => s.post.IsValid).Select(s => s.post));
                AragornNotificationUI.Progress("forge.ready", AragornText.T("AR_Forge_Ready"), forge, quest);
                Log.Message("[Aragorn] Golden forge site generated, Divine Order smith at " + smithCell);
            }
            catch (Exception ex)
            {
                retryTick = Find.TickManager.TicksGame + 600;
                Log.Error("[Aragorn] Forge map generation failure; automatic " +
                    "repair of existing site queued: " + ex);
            }
        }

        // First game tick after map generation, including loaded dev25 maps.
        // Retry only on failure; never continuously strip newly constructed roofs.
        private void VerifyForgeExteriorAfterGeneration(Map map)
        {
            if (forgeExteriorVerified || map == null || !IsForgeMap(map) ||
                forge == null || !forge.Spawned || forge.Map != map) return;
            int now = Find.TickManager.TicksGame;
            if (now < forgeExteriorRetryTick) return;
            forgeExteriorRetryTick = now + 600;
            try
            {
                int removed = ForgeExteriorLayout.RepairOpenRoofAndFog(map);
                forgeExteriorVerified = true;
                Log.Message("[Aragorn] Forge exterior verified after generation/load: " + removed + " natural roof cells removed.");
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Aragorn] Forge exterior repair will retry: " + ex.Message, 392779);
            }
        }

        private void SpawnWave()
        {
            int index = waves++;
            Faction enemy = ProfanedEncounterUtility.GetOrCreateFaction();
            if (enemy == null || site?.Map == null) return;
            Map map = site.Map;
            if (!CellFinder.TryFindRandomEdgeCellWith(c => c.Standable(map),
                map, CellFinder.EdgeRoadChance_Hostile, out IntVec3 edge))
                edge = CellFinder.RandomEdgeCell(map);

            // One shared danger slider: fixed base per wave, scaled by
            // AragornThreat.ScaleCount inside SpawnSiegeWave.
            const int baseCount = 26;
            int count = Mathf.Clamp(baseCount + index * 2, 10, 80);
            // Progressively replace weak ordinary infantry with armored elites,
            // Colossi and Wraiths from the ORIGINAL Profaned PawnKindDefs.
            List<Pawn> attackers = ProfanedEncounterUtility.SpawnSiegeWave(
                map, edge, enemy, count, index);
            if (attackers.Count > 0)
            {
                LordMaker.MakeNewLord(enemy,
                    new LordJob_AragornSiegeNoRetreat(),
                    map, attackers);
                // One native threat letter per actual wave, not per attacker.
                AragornNotificationUI.Attack(AragornNotificationUI.Body(
                    AragornText.T("AR_Notify_ForgeAttackIntro"),
                    AragornNotificationUI.Section(AragornText.T("AR_Notify_EventStatus"),
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_Wave"), (index + 1) + "/" + TotalWaves) + "\n" +
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_Enemies"), attackers.Count.ToString()) + "\n" +
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_Forging"), ProgressPercent + "%")),
                    AragornNotificationUI.Next(AragornText.T("AR_Notify_ForgeAttackNext"))),
                    attackers[0], quest);
                Log.Message("[Aragorn] Forge assault wave " + (index + 1) +
                    " spawned: " + attackers.Count + " Profaned.");
            }
        }

        public bool IsDivineGoldProperty(Thing thing)
        {
            if (thing == null || site == null || !site.HasMap || !thing.Spawned ||
                thing.Map != site.Map || !(thing is Building)) return false;
            return thing.Faction == site.Faction &&
                (thing.Stuff == ThingDefOf.Gold || thing == forge);
        }

        public void NotifyGoldPropertyDamaged(Thing property, Thing instigator)
        {
            if (!IsDivineGoldProperty(property) || instigator == null ||
                instigator.Faction != Faction.OfPlayer) return;
            int now = Find.TickManager.TicksGame;
            if (now - lastPropertyPenaltyTick < 2500) return;
            lastPropertyPenaltyTick = now;
            Faction divine = Find.FactionManager.AllFactionsListForReading.FirstOrDefault(
                f => f != null && f.def == site.Faction.def && !f.Hidden && !f.defeated);
            divine = divine ?? site.Faction;
            int before = divine.GoodwillWith(Faction.OfPlayer);
            divine.TryAffectGoodwillWith(Faction.OfPlayer, -20, canSendMessage: false,
                canSendHostilityLetter: true, reason: HistoryEventDefOf.AttackedBuilding,
                lookTarget: property);
            int after = divine.GoodwillWith(Faction.OfPlayer);
            // Report the observed delta, not the requested -20. Native hostility
            // transitions are still reported by RimWorld itself.
            int delta = after - before;
            AragornNotificationUI.Sanction(AragornText.T("AR_Notify_SanctionTitle"),
                AragornNotificationUI.Body(AragornText.T("AR_Notify_SanctionIntro"),
                    AragornNotificationUI.Section(AragornText.T("AR_Notify_Effects"),
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_Faction"), divine.Name) + "\n" +
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_GoodwillBefore"), before.ToString()) + "\n" +
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_GoodwillAfter"), after.ToString()) + "\n" +
                        AragornNotificationUI.Value(AragornText.T("AR_Notify_GoodwillDelta"), delta.ToString("+0;-0;0"),
                            delta < 0 ? AragornNotificationUI.Negative : delta > 0 ? AragornNotificationUI.Positive : AragornNotificationUI.Gold)),
                    AragornNotificationUI.Next(AragornText.T("AR_Notify_SanctionNext"))), property, quest, delta);
            Log.Warning("[Aragorn] Divine Order golden property attacked by player: " + property);
        }

        public bool CanWaitAtForge(Pawn pawn, out string reason)
        {
            reason = null;
            if (!GhostDefinitions.IsAragorn(pawn) || pawn.Faction != Faction.OfPlayer)
            { reason = AragornText.T("AR_Error_OnlyAragornAtForge"); return false; }
            if (completed || quest?.State != QuestState.Ongoing)
            { reason = AragornText.T("AR_Error_ForgeNotActive"); return false; }
            if (forge == null || !forge.Spawned || !IsForgeMap(pawn.Map))
            { reason = AragornText.T("AR_Error_ForgeMap"); return false; }
            if (!AragornStandCell.InBounds(pawn.Map) || !AragornStandCell.Standable(pawn.Map))
            { reason = AragornText.T("AR_Forge_GuardBlocked"); return false; }
            if (pawn.Downed) { reason = AragornText.T("AR_Error_AragornDowned"); return false; }
            return true;
        }

        // The blacksmith speaks when Aragorn first asks him to begin.
        // On subsequent interruptions, selecting the gizmo resumes instantly.
        public void SpeakToSmith(Pawn pawn)
        {
            if (!CanWaitAtForge(pawn, out string reason))
            {
                AragornGame.Reject(reason);
                return;
            }
            if (siegeStartTick >= 0)
            {
                StartGuarding(pawn);
                return;
            }
            AragornNotificationUI.Confirm(
                AragornText.T("AR_Forge_SmithDialogueTitle"),
                AragornText.T("AR_Forge_SmithDialogue"),
                AragornText.T("AR_Forge_SmithBegin"),
                () => StartGuarding(pawn),
                AragornText.T("AR_Forge_SmithNotYet"));
        }

        public void StartGuarding(Pawn pawn)
        {
            if (!CanWaitAtForge(pawn, out string reason))
            { AragornGame.Reject(reason); return; }
            JobDef jobDef = DefDatabase<JobDef>.GetNamedSilentFail("AR_WaitForAnduril");
            if (jobDef == null) { AragornGame.Reject(AragornText.T("AR_Error_ForgeJobMissing")); return; }
            aragorn = pawn;
            if (pawn.drafter != null && pawn.drafter.Drafted) pawn.drafter.Drafted = false;
            pawn.jobs.StartJob(JobMaker.MakeJob(jobDef, forge, AragornStandCell),
                JobCondition.InterruptForced);
            AragornNotificationUI.Progress("forge.guard", AragornText.F("AR_Forge_Guarding", ProgressPercent, (Math.Max(0, ForgeTicksRequired - progress) / 2500f).ToString("0.0")), pawn, quest);
        }

        private void CompleteForge()
        {
            if (completed) return;
            if (!EquipCompletedAnduril(aragorn, "real forge quest"))
                return;
            completed = true;
            if (quest != null && !quest.Historical)
                quest.End(QuestEndOutcome.Success, sendLetter: false);
            AragornNotificationUI.Success(AragornText.T("AR_Forge_FinishedTitle"),
                AragornText.T("AR_Forge_FinishedBody"), aragorn, quest);
            Log.Message("[Aragorn] Anduril reforged successfully; ghost trials unlocked.");
        }

        private void FailForge(string reason)
        {
            Log.Warning("[Aragorn] Anduril quest failed: " + reason);
            if (quest != null && !quest.Historical)
                quest.End(QuestEndOutcome.Fail, sendLetter: false);
            AragornNotificationUI.Failure(AragornText.T("AR_UI_Failure"),
                AragornNotificationUI.Body(AragornText.T("AR_Notify_ForgeFailIntro"),
                    AragornNotificationUI.Section(AragornText.T("AR_Notify_Cause"), reason, AragornNotificationUI.Negative),
                    AragornNotificationUI.Next(AragornText.T("AR_Notify_ForgeRetry"))), forge, quest);
            quest = null;
            site = null;
            smith = null;
            forge = null;
            aragorn = null;
            built = false;
            forgeExteriorVerified = false;
            forgeExteriorRetryTick = 0;
            defenderSlots = new List<ForgeDefenderSlot>();
            defendersInitialized = false;
            defenderRetryTick = 0;
            offeredLetter = false;
            provisionalAndurilRemoved = false;
            progress = 0;
            waves = 0;
            siegeStartTick = -1;
            nextWaveTick = -1;
            retryTick = Find.TickManager.TicksGame + 2500;
            abandonedSinceTick = -1;
        }
    }

    // Unlike generic raids this siege has no retreat, timeout or theft transition.
    // Downed/dead attackers naturally drop out of the Lord without ordering others home.
    public class LordJob_AragornSiegeNoRetreat : LordJob
    {
        public override StateGraph CreateGraph()
        {
            StateGraph graph = new StateGraph();
            graph.AddToil(new LordToil_AssaultColony());
            return graph;
        }
    }

    public class SitePartWorker_AndurilForge : SitePartWorker
    {
        public override void PostMapGenerate(Map map)
        {
            base.PostMapGenerate(map);
            Current.Game?.GetComponent<AragornForgeGame>()?.PopulateForgeMap(map);
        }
    }

    public class JobDriver_AragornWaitForAnduril : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return Toils_General.Wait(ForgeWaitLength, TargetIndex.A);
        }

        private const int ForgeWaitLength = 40000;
    }

    public class JobDriver_DivineOrderForgeAnduril : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            yield return Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            yield return Toils_General.Wait(40000, TargetIndex.A);
        }
    }

    public static class AndurilForgeBuilder
    {
        // All architecture is vanilla, with gold as real stuff. No graphics files.

        // A 23x19 emergency workshop for partially generated old quest maps.
        // If a major roof/terrain operation fails, building the bench and
        // preserving the smith takes priority over rich architecture.
        public static Thing BuildRecoverySmithy(Map map, Faction owner)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            ThingDef wall = DefDatabase<ThingDef>.GetNamedSilentFail("Wall");
            ThingDef door = DefDatabase<ThingDef>.GetNamedSilentFail("Door");
            ThingDef smithy = DefDatabase<ThingDef>.GetNamedSilentFail("FueledSmithy")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("ElectricSmithy");
            if (wall == null || door == null || smithy == null)
                throw new InvalidOperationException(
                    "[Aragorn] Cannot recover the smithy: vanilla defs absent.");

            IntVec3 center = map.Center;
            var recoveryCells = new List<IntVec3>();
            for (int z = -9; z <= 9; z++)
            for (int x = -11; x <= 11; x++)
                recoveryCells.Add(center + new IntVec3(x, 0, z));
            AragornTrialSitePreparation.RequireSafeClearance(map, recoveryCells);
            for (int z = -9; z <= 9; z++)
            for (int x = -11; x <= 11; x++)
            {
                IntVec3 cell = center + new IntVec3(x, 0, z);
                if (!cell.InBounds(map)) continue;
                try { map.roofGrid.SetRoof(cell, null); }
                catch (Exception ex)
                {
                    Log.WarningOnce("[Aragorn] Emergency forge roof: " +
                        ex.Message, 392522);
                }
                foreach (Thing t in cell.GetThingList(map).ToList())
                {
                    if (t == null || !t.Spawned || t is Pawn) continue;
                    if (!t.def.destroyable) t.DeSpawn(DestroyMode.Vanish);
                    else t.Destroy(DestroyMode.Vanish);
                }
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Soil);
            }
            for (int x = -10; x <= 10; x++)
            for (int z = -8; z <= 8; z++)
            {
                if (Math.Abs(x) != 10 && Math.Abs(z) != 8) continue;
                bool gate = x == 0 && z == -8;
                SpawnBuilding(gate ? door : wall, ThingDefOf.Gold,
                    center + new IntVec3(x, 0, z), map, owner);
            }
            IntVec3 benchCell = center + new IntVec3(0, 0, 5);
            Thing bench = SpawnBuilding(smithy, ThingDefOf.Gold,
                benchCell, map, owner);
            if (bench == null || !bench.Spawned)
                throw new InvalidOperationException(
                    "[Aragorn] Recovery smithy still has no workbench.");
            Log.Warning("[Aragorn] Recovered the empty forge map using a " +
                "smaller golden workshop with accessible smith and player posts.");
            return bench;
        }
        public static Thing Build(Map map, IntVec3 near, Faction owner)
        {
            ThingDef wall = DefDatabase<ThingDef>.GetNamedSilentFail("Wall");
            ThingDef door = DefDatabase<ThingDef>.GetNamedSilentFail("Door");
            ThingDef smithy = DefDatabase<ThingDef>.GetNamedSilentFail("FueledSmithy")
                ?? DefDatabase<ThingDef>.GetNamedSilentFail("ElectricSmithy");
            ThingDef sarcophagus = DefDatabase<ThingDef>.GetNamedSilentFail("Sarcophagus");
            TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("GoldTile")
                ?? DefDatabase<TerrainDef>.GetNamedSilentFail("FineTile");
            if (wall == null || smithy == null) return null;

            // Deterministic retry position: a second attempt MUST rebuild
            // the same forge, not select a random new partially blocked site.
            IntVec3 center = map.Center;
            const int rx = ForgeExteriorLayout.WallX, rz = ForgeExteriorLayout.WallZ;
            // Prepare the full hall + margin BEFORE golden masonry, not just
            // the vegetation. Mountains used to silently suppress all walls
            // and even the smith's only workbench.
            AragornTrialSitePreparation.ClearFootprint(map, center, 31, 27, 2);
            // Grand gold hall with two side rooms and gaps in the ramparts.
            for (int dx = -rx; dx <= rx; dx++)
            for (int dz = -rz; dz <= rz; dz++)
            {
                IntVec3 c = center + new IntVec3(dx, 0, dz);
                if (!c.InBounds(map)) continue;
                // Remove all existing trees and bushes before applying floors.
                ClearVegetation(map, c);
                if (floor != null && c.Standable(map))
                {
                    try { map.terrainGrid.SetTerrain(c, floor); } catch { }
                }

                bool outside = Math.Abs(dx) == rx || Math.Abs(dz) == rz;
                bool innerWall = (Math.Abs(dx) == 7 && Math.Abs(dz) <= 6 &&
                    dz != -2 && dz != 2);
                bool columns = Math.Abs(dx) == 5 && (dz == 5 || dz == -5);
                if (!outside && !innerWall && !columns) continue;
                if (outside && (Math.Abs(dx) < 2 && Math.Abs(dz) == rz)) // main gates
                {
                    if (dx == 0 && door != null)
                        SpawnBuilding(door, ThingDefOf.Gold, c, map, owner);
                    continue;
                }
                // Broken gold walls on the western side: tempting salvage.
                if (dx == -rx && dz >= 2 && dz <= 4) continue;
                SpawnBuilding(wall, ThingDefOf.Gold, c, map, owner);
            }

            if (sarcophagus != null)
            {
                foreach (int dx in new[] { -9, 9 })
                foreach (int dz in new[] { -5, 0, 5 })
                    SpawnBuilding(sarcophagus, ThingDefOf.Gold,
                        center + new IntVec3(dx, 0, dz), map, owner);
            }
            // Forge in the NORTH of the hall, smith and Aragorn face it from south.
            IntVec3 forgePos = center + new IntVec3(0, 0, 5);
            Thing bench = SpawnBuilding(smithy, ThingDefOf.Gold, forgePos, map, owner);
            if (bench == null || !bench.Spawned)
                throw new InvalidOperationException(
                    "[Aragorn] Workbench missing after golden forge construction.");
            Log.Message("[Aragorn] Gold forge hall built (" + (2 * rx + 1)
                + " x " + (2 * rz + 1) + ") at " + center
                + "; workstation: " + smithy.defName + ".");
            return bench;
        }

        private static void ClearVegetation(Map map, IntVec3 cell)
        {
            if (!cell.InBounds(map)) return;
            foreach (Thing thing in cell.GetThingList(map).ToList())
                if (thing.def.category == ThingCategory.Plant)
                    thing.Destroy(DestroyMode.Vanish);
        }

        private static Thing SpawnBuilding(ThingDef def, ThingDef stuff, IntVec3 cell, Map map, Faction owner)
        {
            if (def == null || !cell.InBounds(map)) return null;
            if (cell.GetThingList(map).Any(t => t is Building)) return null;
            try
            {
                Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff : null);
                ClearVegetation(map, cell);
                Thing placed = GenSpawn.Spawn(thing, cell, map, Rot4.North, WipeMode.Vanish);
                if (placed != null && owner != null && placed.def.CanHaveFaction)
                    placed.SetFaction(owner);
                return placed;
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Aragorn] Could not build gold architecture: " +
                    def.defName + " / " + ex.Message, 756710);
                return null;
            }
        }
    }
}
