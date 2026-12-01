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
    // Saved once per RimWorld save. Trial encounters take place in separate world-map crypts.
    public sealed partial class AragornGame : GameComponent
    {
        public AragornGame(Game game) { }
        public int Unlocked = 0;
        private int lastSummonTick = -1000000;
        private int summonedUntil = -1;
        private int lastKingLightning = -1000000;
        private int lastSpinTick = -1000000;
        private Pawn spinEffectPawn;
        private int spinEffectStartTick = -1;
        private List<Pawn> ghosts = new List<Pawn>();
        // Saved summoner reference ensures the army cannot outlive Aragorn.
        private Pawn summoner;
        private List<int> initializedAragornIds = new List<int>();
        private Pawn trialBoss;
        private Site trialSite;
        private Quest trialQuest;
        private List<Pawn> trialGuards = new List<Pawn>();
        private Pawn trialAragorn; // Save the original, sword-bearing quest participant.
        private Map trialMap;
        private int trialIndex = -1;
        private int trialAbandonedSinceTick = -1;
        private int nextTrialReofferTick = -1;
        private Pawn pendingTrialRetryAragorn;
        private bool cleanUpInProgress;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref Unlocked, "unlocked", 0);
            Scribe_Values.Look(ref lastSummonTick, "lastSummonTick", -1000000);
            Scribe_Values.Look(ref summonedUntil, "summonedUntil", -1);
            Scribe_Values.Look(ref lastKingLightning, "lastKingLightning", -1000000);
            Scribe_Values.Look(ref lastSpinTick, "lastSpinTick", -1000000);
            Scribe_Values.Look(ref trialIndex, "trialIndex", -1);
            Scribe_Values.Look(ref trialAbandonedSinceTick, "trialAbandonedSinceTick", -1);
            Scribe_Values.Look(ref nextTrialReofferTick, "nextTrialReofferTick", -1);
            Scribe_References.Look(ref pendingTrialRetryAragorn, "pendingTrialRetryAragorn");
            Scribe_Collections.Look(ref ghosts, "ghosts", LookMode.Reference);
            Scribe_References.Look(ref summoner, "arGhostSummoner");
            Scribe_Collections.Look(ref initializedAragornIds, "initializedAragornIds", LookMode.Value);
            Scribe_References.Look(ref trialBoss, "trialBoss");
            Scribe_References.Look(ref trialSite, "trialSite");
            Scribe_References.Look(ref trialQuest, "trialQuest");
            Scribe_Collections.Look(ref trialGuards, "trialGuards", LookMode.Reference);
            Scribe_References.Look(ref trialAragorn, "trialAragorn");
            Scribe_References.Look(ref trialMap, "trialMap");
            ExposeCampaignTrial();
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (ghosts == null) ghosts = new List<Pawn>();
                if (trialGuards == null) trialGuards = new List<Pawn>();
                if (initializedAragornIds == null) initializedAragornIds = new List<int>();
            }
        }

        private static int Ticks => Find.TickManager.TicksGame;
        private static bool IsPlayerGhost(Pawn pawn) =>
            pawn != null && !pawn.Destroyed && pawn.Faction == Faction.OfPlayer
            && GhostDefinitions.IsGhost(pawn);

        // Recover previously summoned specters even when an old save or an
        // earlier Summon() call lost them from the saved reference list.
        private List<Pawn> CollectPlayerGhosts()
        {
            var found = new HashSet<Pawn>();
            foreach (Pawn ghost in ghosts)
                if (IsPlayerGhost(ghost)) found.Add(ghost);
            if (Find.Maps != null)
                foreach (Map map in Find.Maps)
                    foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                        if (IsPlayerGhost(pawn)) found.Add(pawn);
            return found.ToList();
        }

        private bool AnySummoned => CollectPlayerGhosts().Any(p => p.Spawned && !p.Dead);
        public bool HasSummonedGhosts => CollectPlayerGhosts().Any(p => p.Spawned || p.Corpse != null);
        public bool IsSummonedKing(Pawn pawn) => IsSummoned(pawn) && (pawn.kindDef.defName == "AR_GhostSpiritKing" || pawn.kindDef.defName == "AR_GhostKing") && pawn.Spawned && !pawn.Dead && !pawn.Downed;
        public bool IsSummoned(Pawn pawn) => IsPlayerGhost(pawn) && (ghosts.Contains(pawn) || pawn.Spawned);
        public int ActiveSpiritCount => CollectPlayerGhosts().Count(p => p.Spawned && !p.Dead);
        internal int CombatReadySpiritCount => CollectPlayerGhosts().Count(p => p.Spawned && !p.Dead && !p.Downed);
        public int SummonDurationRemaining => Math.Max(0, summonedUntil - Ticks);
        public int SummonCooldownRemaining => Math.Max(0, lastSummonTick + 32500 - Ticks);
        public int LightningCooldownRemaining => Math.Max(0, lastKingLightning + 3750 - Ticks);
        public int SpinCooldownRemaining => Math.Max(0, lastSpinTick + 1500 - Ticks); // Prototype: 0.6 in-game hours.

        internal bool ChronicleOnMap(Map map) => map != null && trialIndex >= 0 &&
            trialMap == map && trialQuest != null && !trialQuest.Historical;

        internal ChronicleStatus ChronicleTrial()
        {
            if (trialIndex < 0) return null;
            int cls = ClassNumber(trialIndex);
            var s = ChronicleStatus.For(trialQuest, trialSite, false,
                AragornText.T("AR_Class_Title" + cls));
            if (s == null) return null;
            // A legacy single-spirit battle keeps its original objective.
            if (trialMap != null && !trialCampaignActive)
            {
                s.Brief = AragornText.T("AR_Trial_Description");
                s.Reward = GhostDefinitions.Names[trialIndex];
                s.Body = AragornNotificationUI.Value(AragornText.T("AR_Book_RemainingEnemies"),
                    ChronicleStatus.Active(trialGuards).ToString());
                s.Next = AragornText.T("AR_UI_TrialLegacy");
                s.Focus = trialBoss;
                return s;
            }
            s.Brief = AragornText.T("AR_Class_Description" + cls);
            s.Reward = AragornText.T(new[] { "AR_Book_RewardSword", "AR_Book_RewardArcher",
                "AR_Book_RewardBombardier", "AR_Book_RewardAxe", "AR_Book_RewardCaptain", "AR_Book_RewardKing" }[cls]);
            if (!s.Ready) return s;
            if (trialMap == null)
            {
                s.Next = AragornText.T("AR_UI_Preparing");
                return s;
            }
            var guards = trialGuards.Concat(trialMap.mapPawns.AllPawnsSpawned.Where(p =>
                p != null && !GhostDefinitions.IsGhost(p) && p.Faction != Faction.OfPlayer &&
                p.Faction?.def?.defName == "BotchJob_ProfanedFaction")).Distinct().ToList();
            int remaining = ChronicleStatus.Active(guards);
            int defeated = Enumerable.Range(0, TrialSpiritCount).Count(i => trialDefeatedSpiritIndices.Contains(i));
            int opened = Enumerable.Range(0, TrialSpiritCount).Count(MarkerActivated);
            int waveCleared = TrialHasWaves ? Math.Max(0, trialWavesSpawned - (TrialGuardsCleared ? 0 : 1)) : 0;
            s.Body = AragornNotificationUI.Body(
                ChronicleStatus.Step(AragornText.T("AR_Book_Preparation"), TrialReadyToOpen,
                    AragornNotificationUI.Value(AragornText.T("AR_Book_RemainingEnemies"), remaining.ToString()) +
                    (TrialHasWaves && !(trialPreparationComplete && trialWavesSpawned < 3) ?
                        "\n" + ChronicleStatus.Count(AragornText.T("AR_Book_WavesArrived"), trialWavesSpawned, 3) +
                        "\n" + ChronicleStatus.Count(AragornText.T("AR_Book_WavesCleared"), waveCleared, 3) : "")),
                ChronicleStatus.Count(AragornText.T("AR_Book_Coffins"), opened, TrialSpiritCount),
                ChronicleStatus.Count(AragornText.T("AR_Book_Spirits"), defeated, TrialSpiritCount),
                AragornNotificationUI.Value(AragornText.T("AR_Book_ActiveSpirits"), ChronicleStatus.Active(trialGhosts).ToString()),
                AragornNotificationUI.Value(AragornText.T("AR_Book_ArmyUnlocked"), Unlocked + "/13"));
            s.Next = !TrialReadyToOpen ? TrialOpeningRequirement :
                RemainingMarkers > 0 ? AragornText.T("AR_Notify_OpenRemaining") :
                defeated < TrialSpiritCount ? AragornText.T("AR_Notify_DefeatSpirits") :
                AragornText.T("AR_Notify_AwaitCompletion");
            s.Focus = !TrialReadyToOpen ? guards.FirstOrDefault(p => p != null && p.Spawned && !p.Dead && !p.Downed) :
                RemainingMarkers > 0 ? SealedSarcophagi().Select(x => x.grave).FirstOrDefault() :
                trialGhosts.FirstOrDefault(p => p != null && p.Spawned && !p.Dead && !p.Downed);
            return s;
        }

        public override void GameComponentTick()
        {
            // Animated circular slash: emit a moving turquoise arc for 0.6 s.
            // Unlike the old single dust puff this stays visible over time.
            if (spinEffectPawn != null)
            {
                if (Ticks > spinEffectStartTick + 36 ||
                    !spinEffectPawn.Spawned || spinEffectPawn.Dead)
                    spinEffectPawn = null;
                else if (Ticks % 2 == 0)
                    DrawSpinSlash(spinEffectPawn, Ticks - spinEffectStartTick);
            }
            if (Ticks % 60 != 0) return;
            if (AragornMod.Config == null) return;
            if (summoner != null && (summoner.Dead || summoner.Destroyed))
            {
                RecallAll("AR_Msg_SummonerLost");
                summoner = null;
            }

            if (Ticks % 600 == 0) GhostDefinitions.RefreshQuestArmorOnLoadedMaps();
            // Upgrade surviving tracked quest combatants in existing saves;
            // leave unrelated Profaned raids and settlements alone.
            foreach (Pawn guard in trialGuards)
                if (guard != null && guard.Spawned && guard.Faction != Faction.OfPlayer)
                    GhostDefinitions.EnsureQuestArmor(guard);
            foreach (Map map in Find.Maps)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (GhostDefinitions.IsGhost(pawn))
                        GhostDefinitions.EnsureQuestArmor(pawn);
                    // Captive quest Aragorn is prepared only AFTER joining the player.
                    // This avoids handing Anduril to the prisoner's hostile captors.
                    if (IsPlayerGhost(pawn) && !ghosts.Contains(pawn))
                    {
                        ghosts.Add(pawn);
                        Log.Message("[Aragorn] Recovered orphaned summoned spirit: " + pawn.LabelShortCap);
                    }
                    if (GhostDefinitions.IsAragorn(pawn) && pawn.Faction == Faction.OfPlayer)
                    {
                        if (!initializedAragornIds.Contains(pawn.thingIDNumber))
                        {
                            initializedAragornIds.Add(pawn.thingIDNumber);
                            PrepareAragorn(pawn);
                        }
                        else if (Ticks % 600 == 0)
                        {
                            // Repairs older saved Aragorns as well: traits were not deterministic in v0.1.
                            EnsureAragornTraits(pawn);
                            EnsureAragornAppearance(pawn);
                        }
                    }
                }
            }

            for (int i = ghosts.Count - 1; i >= 0; i--)
            {
                Pawn ghost = ghosts[i];
                if (ghost == null || ghost.Destroyed || !ghost.Spawned || ghost.Dead || ghost.Downed)
                {
                    RemoveGhost(ghost);
                    ghosts.RemoveAt(i);
                    continue;
                }
                // ToolUser spirits carry their fixed weapon, including survivors
                // from v0.10 whose equipment tracker was still absent.
                GhostDefinitions.EnsureGhostWeapon(ghost);
                GhostDefinitions.NormalizeGeneratedName(ghost);
                // Always drafted: combat commands only; no work schedule/hauling.
                if (ghost.drafter != null && !ghost.drafter.Drafted) ghost.drafter.Drafted = true;
                if (ghost.needs != null) ghost.needs.AddOrRemoveNeedsAsAppropriate();
                // Temporary ghost-blue aura particle. Full art/render layer is the next milestone.
                if (Ticks % 180 == 0)
                    FleckMaker.ThrowDustPuffThick(ghost.DrawPos, ghost.Map, .55f, new Color(.16f, .91f, .83f, .65f));
            }
            if (summonedUntil > 0 && Ticks >= summonedUntil)
            {
                RecallAll("AR_Msg_SummonExpired");
            }
            RefreshKinglyCommand();
            CheckTrialOutcome();
            CheckTrialAbandoned();
            TryReofferTrial();
            AutoCastBossKing();
        }

        // Development-only shortcut, intentionally never accessible in a normal game.
        // Completes this MOD's story quests; does not affect unrelated RimWorld quests.
        public void DevCompleteAragornStory(Pawn aragorn)
        {
            if (!Prefs.DevMode || aragorn == null || !GhostDefinitions.IsAragorn(aragorn)
                || aragorn.Faction != Faction.OfPlayer)
                return;
            try
            {
                var rescue = Current.Game?.GetComponent<AragornRescueGame>();
                rescue?.DevCompleteForTesting(aragorn);

                var forge = Current.Game?.GetComponent<AragornForgeGame>();
                forge?.DevCompleteForTesting(aragorn);

                if (trialQuest != null && !trialQuest.Historical)
                {
                    if (trialQuest.State == QuestState.NotYetAccepted)
                        trialQuest.Accept(aragorn);
                    trialQuest.End(QuestEndOutcome.Success, sendLetter: false);
                }
                trialQuest = null;
                trialBoss = null;
                trialSite = null;
                trialMap = null;
                trialAragorn = null;
                trialIndex = -1;
                trialGuards.Clear();
                ResetCampaignTrial();

                Unlocked = 13;
                Current.Game?.GetComponent<AragornMechQuestGame>()?.DevUnlock(aragorn);
                lastSummonTick = -1000000; // summon can be tested immediately
                PrepareAragorn(aragorn, showMessage: false);
                // The forge game has already granted the sword via the
                // SAME method used when the quest finishes naturally.
                // Avoid equipping a second replacement sword afterwards.
                if (!GhostDefinitions.HasAnduril(aragorn) &&
                    !AragornForgeGame.EquipCompletedAnduril(aragorn, "DEV fallback"))
                    throw new InvalidOperationException(AragornText.T("AR_Dev_AndurilFailed"));
                Log.Message("[Aragorn] Dev Anduril: " + aragorn.equipment.Primary.def.defName
                    + " (" + aragorn.equipment.Primary.def.graphicData?.texPath + ")");
                Log.Message("[Aragorn] Dev only: rescue, Anduril forge, 13 ghost trials "
                    + "and Mechanoid fortress quest completed in this save.");
                AragornNotificationUI.SuccessFeedback(AragornText.T("AR_Msg_DevComplete"), aragorn);
            }
            catch (Exception ex)
            {
                Log.Error("[Aragorn] Dev quest completion failed: " + ex);
                AragornNotificationUI.Reject(AragornText.F("AR_Msg_DevFailed", ex.Message));
            }
        }

        // Separate developer shortcut for repeated skill/targeting tests.
        public void DevResetCooldowns(Pawn pawn)
        {
            if (!Prefs.DevMode || !GhostDefinitions.IsAragorn(pawn) ||
                pawn.Faction != Faction.OfPlayer) return;
            lastSummonTick = -1000000;
            lastKingLightning = -1000000;
            lastSpinTick = -1000000;
            Current.Game?.GetComponent<AragornMechQuestGame>()?.DevResetCooldown();
            AragornNotificationUI.SuccessFeedback(AragornText.T("AR_Msg_CooldownsReset"),
                pawn);
        }

        public bool CanSummon(Pawn pawn, out string reason)
        {
            reason = null;
            if (!GhostDefinitions.HasAnduril(pawn) || pawn == null || !pawn.Spawned)
            {
                reason = AragornText.T("AR_Error_MustHoldAnduril");
                return false;
            }
            var forgeQuest = Current.Game?.GetComponent<AragornForgeGame>();
            if (forgeQuest == null || !forgeQuest.Completed)
            { reason = AragornText.T("AR_Error_ForgeFirst"); return false; }
            if (Unlocked == 0) { reason = AragornText.T("AR_Error_TrialFirst"); return false; }
            if (AnySummoned) { reason = AragornText.T("AR_Error_AlreadySummoned"); return false; }
            if (SummonCooldownRemaining > 0)
            {
                reason = AragornAbilityUI.CooldownReason(SummonCooldownRemaining);
                return false;
            }
            return true;
        }

        public void Summon(Pawn aragorn)
        {
            if (!CanSummon(aragorn, out string reason)) { Reject(reason); return; }
            // Never erase references to existing ghosts; otherwise they become
            // unrecallable and subsequent waves keep accumulating on the map.
            if (CollectPlayerGhosts().Any(p => p.Spawned && !p.Dead))
            {
                Reject(AragornText.T("AR_Error_RecallFirst"));
                return;
            }
            ghosts.RemoveAll(p => p == null || p.Destroyed || p.Dead || !p.Spawned);
            for (int i = 0; i < Unlocked && i < 13; i++)
            {
                Pawn ghost = CreateGhost(i, Faction.OfPlayer);
                if (ghost == null) continue;
                IntVec3 loc = CellFinder.RandomClosewalkCellNear(aragorn.Position, aragorn.Map, 7);
                GenSpawn.Spawn(ghost, loc, aragorn.Map);
                if (ghost.drafter != null) ghost.drafter.Drafted = true;
                ghosts.Add(ghost);
            }
            summoner = aragorn;
            lastSummonTick = Ticks;
            summonedUntil = Ticks + AragornMod.Config.summonHours * 2500;
            RefreshKinglyCommand();
            int requested = Math.Max(0, Math.Min(Unlocked, 13));
            int present = ghosts.Count(p => p != null && p.Spawned && !p.Dead && !p.Destroyed);
            string report = AragornText.F("AR_Ability_SummonResult", present, requested,
                AragornAbilityUI.Duration(AragornMod.Config.summonHours * 2500));
            if (present < requested || present == 0)
                AragornNotificationUI.Warn(report, aragorn);
            else
                AragornNotificationUI.SuccessFeedback(report, aragorn);
        }

        public void RecallAll(string reasonKey = "AR_Msg_Recalled")
        {
            if (cleanUpInProgress) return;
            cleanUpInProgress = true;
            int presentBefore = 0, removed = 0;
            try
            {
                var targets = CollectPlayerGhosts();
                foreach (Pawn ghost in targets)
                {
                    // Count only pawns or corpses present at the start of this
                    // removal. The original cleanup path is intentionally unchanged.
                    Corpse corpseBefore = ghost.Corpse;
                    bool wasPresent = RecallTargetPresent(ghost, corpseBefore);
                    if (wasPresent) presentBefore++;
                    try { RemoveGhost(ghost); }
                    catch (Exception ex)
                    {
                        Log.Error("[Aragorn] Rückruf fehlgeschlagen für " + ghost?.LabelShortCap + ": " + ex);
                    }
                    if (wasPresent && !RecallTargetPresent(ghost, corpseBefore)) removed++;
                }
                ghosts.Clear();
                summonedUntil = -1;
                summoner = null;
                Log.Message("[Aragorn] Recall: " + removed + "/" + presentBefore + " present pawns/corpses removed.");
            }
            finally { cleanUpInProgress = false; }
            string cause = AragornText.T(reasonKey == "AR_Msg_SummonerLost" ?
                "AR_Ability_RecallDeath" : reasonKey == "AR_Msg_SummonExpired" ?
                "AR_Ability_RecallExpiry" : "AR_Ability_RecallManual");
            int remaining = presentBefore - removed;
            string report = cause + " " + AragornText.F("AR_Ability_RecallResult", removed, presentBefore, remaining);
            if (remaining > 0)
                report += " " + AragornText.T("AR_Ability_RecallIncomplete");
            if (remaining > 0 || reasonKey == "AR_Msg_SummonerLost" || reasonKey == "AR_Msg_SummonExpired")
                AragornNotificationUI.Warn(report);
            else
                AragornNotificationUI.Feedback(report);
        }

        private static bool RecallTargetPresent(Pawn ghost, Corpse originalCorpse) =>
            (ghost != null && ghost.Spawned && !ghost.Destroyed) ||
            (originalCorpse != null && !originalCorpse.Destroyed) ||
            (ghost?.Corpse != null && !ghost.Corpse.Destroyed);

        // Called from Pawn.Kill as well as the periodic safety check.
        public void NotifyAragornDied(Pawn pawn)
        {
            if (!GhostDefinitions.IsAragorn(pawn) ||
                pawn.Faction != Faction.OfPlayer || !HasSummonedGhosts) return;
            if (summoner == null || summoner == pawn)
            {
                RecallAll("AR_Msg_SummonerLost");
                Log.Message("[Aragorn] Aragorn died: recall cleanup requested.");
            }
        }

        private static void RemoveGhost(Pawn pawn)
        {
            if (pawn == null) return;
            if (pawn.equipment != null) pawn.equipment.DestroyAllEquipment();
            if (pawn.Corpse != null && !pawn.Corpse.Destroyed) pawn.Corpse.Destroy(DestroyMode.Vanish);
            else if (!pawn.Destroyed && pawn.Spawned) pawn.Destroy(DestroyMode.Vanish);
        }

        public static Pawn CreateGhost(int i, Faction faction)
        {
            if (i < 0 || i >= GhostDefinitions.PawnKinds.Length) return null;
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(GhostDefinitions.PawnKinds[i]);
            if (kind == null) { Log.Error("[Aragorn] Missing PawnKind for index " + i); return null; }
            // Generate a combat-only ToolUser without human backgrounds, apparel,
            // equipment, relationships, ideology, addictions or age traits.
            var request = new PawnGenerationRequest(kind, faction,
                forceGenerateNewPawn: true, canGeneratePawnRelations: false,
                allowPregnant: false, allowFood: false, allowAddictions: false,
                forceNoIdeo: true, forceNoBackstory: true, forbidAnyTitle: true,
                forceBaselinerChance: 1f, dontGiveWeapon: true,
                maximumAgeTraits: 0, minimumAgeTraits: 0, forceNoGear: true);
            Pawn pawn = PawnGenerator.GeneratePawn(request);
            pawn.Name = new NameSingle(GhostDefinitions.Names[i]);
            if (pawn.story != null)
            {
                // forceNoBackstory was already supplied to PawnGenerator.
                // Do NOT assign Childhood = null: RimWorld 1.6's Childhood setter
                // dereferences value.spawnCategories and throws NullReferenceException.
                pawn.story.title = null;
                if (pawn.story.traits != null)
                    foreach (Trait trait in pawn.story.traits.allTraits.ToList())
                        if (trait.sourceGene == null) pawn.story.traits.RemoveTrait(trait);
            }
            if (pawn.apparel != null)
                foreach (Apparel app in pawn.apparel.WornApparel.ToList())
                    app.Destroy(DestroyMode.Vanish);
            // No randomly generated bionic parts, wounds or implants.
            if (pawn.health != null) pawn.health.Reset();
            // With Biotech disabled the gene tracker may be absent; don't touch it.
            if (ModsConfig.BiotechActive && pawn.genes != null)
                foreach (Gene gene in pawn.genes.GenesListForReading.ToList()) pawn.genes.RemoveGene(gene);
            if (pawn.story != null)
            {
                pawn.story.skinColorOverride = new Color(.25f, .85f, .77f);
                pawn.story.HairColor = new Color(.38f, .92f, .84f);
                pawn.Drawer.renderer.SetAllGraphicsDirty();
            }
            if (pawn.needs != null) pawn.needs.AddOrRemoveNeedsAsAppropriate();
            // ToolUser is non-humanlike but has a real weapon tracker.
            // The original weapon is permanently locked via Harmony patches.
            GhostDefinitions.EnsureGhostWeapon(pawn);
            GhostDefinitions.EnsureQuestArmor(pawn);
            return pawn;
        }

        private void RefreshKinglyCommand()
        {
            HediffDef status = DefDatabase<HediffDef>.GetNamedSilentFail("AR_KinglyCommand");
            if (status == null) return;
            Pawn king = ghosts.FirstOrDefault(IsSummonedKing);
            foreach (Pawn g in ghosts)
            {
                if (g == null || g.health == null || (g.kindDef.defName == "AR_GhostSpiritKing" || g.kindDef.defName == "AR_GhostKing")) continue;
                bool shouldHave = king != null && g.Spawned && g.Map == king.Map && !g.Dead && !g.Downed;
                bool has = g.health.hediffSet.HasHediff(status);
                if (shouldHave && !has) g.health.AddHediff(status);
                else if (!shouldHave && has) g.health.RemoveHediff(g.health.hediffSet.GetFirstHediffOfDef(status));
            }
        }

        public bool CanStartTrial(Pawn aragorn, out string reason)
        {
            reason = null;
            var forgeQuest = Current.Game?.GetComponent<AragornForgeGame>();
            if (forgeQuest == null || !forgeQuest.Completed)
            { reason = AragornText.T("AR_Error_CompleteForge"); return false; }
            if (!GhostDefinitions.HasAnduril(aragorn)) { reason = AragornText.T("AR_Error_NeedsAnduril"); return false; }
            if (Unlocked >= 13) { reason = AragornText.T("AR_Error_AllSpiritsUnlocked"); return false; }
            if (trialIndex >= 0)
            { reason = AragornText.T("AR_Error_TrialRunning"); return false; }
            return true;
        }

        // The gizmo now opens a real world-map trial; no hostiles spawn on home maps.
        public void StartTrial(Pawn aragorn)
        {
            if (!CanStartTrial(aragorn, out string reason)) { Reject(reason); return; }
            Faction hostile = ProfanedEncounterUtility.GetOrCreateFaction();
            if (hostile == null)
            {
                Reject(AragornText.T("AR_Error_ProfanedMissing"));
                return;
            }
            SitePartDef part = DefDatabase<SitePartDef>.GetNamedSilentFail("AR_GhostTrialCamp");
            QuestScriptDef root = DefDatabase<QuestScriptDef>.GetNamedSilentFail("AR_GhostTrialQuest");
            if (part == null || root == null)
            {
                Reject(AragornText.T("AR_Error_TrialDefsMissing"));
                Log.Error("[Aragorn] Missing AR_GhostTrialCamp or AR_GhostTrialQuest.");
                return;
            }
            if (!TileFinder.TryFindNewSiteTile(out PlanetTile tile, minDist: 5, maxDist: 20)
                && !TileFinder.TryFindNewSiteTile(out tile, minDist: 2, maxDist: 35))
            {
                Reject(AragornText.T("AR_Error_NoWorldTile"));
                return;
            }
            try
            {
                Site site = SiteMaker.MakeSite(part, tile, hostile,
                    ifHostileThenMustRemainHostile: false,
                    threatPoints: AragornThreat.Points(1.25f));
                int groupIndex = ClassNumber(Unlocked);
                int firstGhost = ClassStart(Unlocked);
                site.customLabel = AragornText.F("AR_Class_Site", groupIndex + 1, GhostDefinitions.Names[firstGhost]);
                Find.WorldObjects.Add(site);

                Quest quest = Quest.MakeRaw();
                quest.root = root;
                quest.name = AragornText.T("AR_Class_Title" + groupIndex);
                quest.description = AragornText.T("AR_Class_Description" + groupIndex);
                quest.acceptanceExpireTick = -1;
                quest.SetNotYetAccepted();
                quest.AddPart(new QuestPart_AragornRescueTarget { site = site });
                Find.QuestManager.Add(quest);
                quest.Accept(aragorn);

                trialIndex = firstGhost;
                trialSite = site;
                trialQuest = quest;
                trialAragorn = aragorn;
                trialMap = null;
                trialBoss = null;
                trialGuards.Clear();
                ResetCampaignTrial();
                AragornNotificationUI.Accepted(trialQuest, site);
                Log.Message("[Aragorn] Class trial " + (groupIndex + 1) + "/6 at " + tile);
            }
            catch (Exception ex)
            {
                Log.Error("[Aragorn] Geisterkrypta konnte nicht erstellt werden: " + ex);
                Reject(AragornText.T("AR_Error_TrialCreate"));
            }
        }

        public void PopulateTrialMap(Map map)
        {
            PopulateClassTrial(map);
        }

        private void CheckTrialAbandoned()
        {
            if (trialIndex < 0) return;
            if (trialQuest != null && trialQuest.Historical)
            {
                QueueTrialRetry();
                return;
            }
            // Only check departure after the player has actually visited.
            if (trialMap == null && trialBoss == null) return;
            bool absent = trialSite == null || !trialSite.HasMap ||
                !AragornThreat.HasPlayerPawns(trialSite.Map);
            if (!absent) trialAbandonedSinceTick = -1;
            else if (trialAbandonedSinceTick < 0) trialAbandonedSinceTick = Ticks;
            else if (Ticks - trialAbandonedSinceTick >= 1200)
                QueueTrialRetry();
        }

        private void QueueTrialRetry(bool technical = false)
        {
            Pawn hero = trialAragorn;
            Quest previousQuest = trialQuest;
            bool needsReport = previousQuest != null && !previousQuest.Historical;
            if (trialQuest != null && !trialQuest.Historical)
                trialQuest.End(QuestEndOutcome.Fail, sendLetter: false);
            trialQuest = null;
            trialBoss = null;
            trialSite = null;
            trialMap = null;
            trialIndex = -1;
            trialGuards.Clear();
            ResetCampaignTrial();
            trialAragorn = null;
            trialAbandonedSinceTick = -1;
            if (hero != null && !hero.Dead && !hero.Destroyed)
            {
                pendingTrialRetryAragorn = hero;
                nextTrialReofferTick = Ticks + 600;
            }
            if (needsReport)
            {
                bool retry = hero != null && !hero.Dead && !hero.Destroyed;
                string detail = AragornNotificationUI.Body(
                    AragornText.T(technical ? "AR_Notify_TrialTechnical" : "AR_Notify_TrialAbortIntro"),
                    retry ? AragornNotificationUI.Next(AragornText.T("AR_Notify_RetryOffer")) : "");
                if (technical)
                    AragornNotificationUI.Technical(AragornText.T("AR_Notify_TechnicalTitle"), detail, hero, previousQuest);
                else
                    AragornNotificationUI.Failure(AragornText.T("AR_UI_Failure"), detail, hero, previousQuest);
            }
        }

        private void TryReofferTrial()
        {
            if (pendingTrialRetryAragorn == null || trialIndex >= 0 ||
                Ticks < nextTrialReofferTick) return;
            Pawn hero = pendingTrialRetryAragorn;
            if (hero.Dead || hero.Destroyed || Unlocked >= 13)
            {
                pendingTrialRetryAragorn = null;
                return;
            }
            nextTrialReofferTick = Ticks + 600;
            if (CanStartTrial(hero, out string reason))
            {
                StartTrial(hero);
                if (trialIndex >= 0)
                    pendingTrialRetryAragorn = null;
            }
        }

        private void CheckTrialOutcome()
        {
            if (trialCampaignActive) { TickClassTrial(); return; }
            if (trialBoss == null || trialIndex < 0) return;
            if (!trialBoss.Dead && !trialBoss.Downed) return;
            if (trialGuards.Any(g => g != null && g.Spawned && !g.Dead && !g.Downed))
                return;
            // Knocked-down Aragorn still counts if he started armed and stays alive on the map.
            bool validAragorn = trialMap != null && trialAragorn != null &&
                trialAragorn.Spawned && !trialAragorn.Dead && trialAragorn.Map == trialMap;
            if (validAragorn && trialIndex == Unlocked)
            {
                Unlocked++;
                if (trialQuest != null && !trialQuest.Historical)
                    trialQuest.End(QuestEndOutcome.Success, sendLetter: false);
                AragornNotificationUI.Success(AragornText.T("AR_UI_Success"),
                    AragornText.F("AR_Trial_Unlocked", GhostDefinitions.Names[trialIndex], Unlocked), trialAragorn, trialQuest);
            }
            else
            {
                if (trialQuest != null && !trialQuest.Historical)
                    trialQuest.End(QuestEndOutcome.Fail, sendLetter: false);
                AragornNotificationUI.Failure(AragornText.T("AR_UI_Failure"),
                    AragornText.T("AR_Trial_Failed"), trialAragorn, trialQuest);
                if (trialAragorn != null && !trialAragorn.Dead && !trialAragorn.Destroyed)
                {
                    pendingTrialRetryAragorn = trialAragorn;
                    nextTrialReofferTick = Ticks + 600;
                }
            }
            trialAbandonedSinceTick = -1;
            trialBoss = null;
            trialMap = null;
            trialAragorn = null;
            trialSite = null;
            trialQuest = null;
            trialGuards.Clear();
            trialIndex = -1;
            ResetCampaignTrial();
        }

        public void StartSpin(Pawn aragorn)
        {
            if (!GhostDefinitions.HasAnduril(aragorn) || aragorn.Map == null) return;
            if (SpinCooldownRemaining > 0) { Reject(AragornAbilityUI.CooldownReason(SpinCooldownRemaining)); return; }
            lastSpinTick = Ticks;
            spinEffectPawn = aragorn;
            spinEffectStartTick = Ticks;
            DrawSpinSlash(aragorn, 0);
            var origin = aragorn.Position;
            int targeted = 0, damaged = 0, pushed = 0;
            float actualDamage = 0f;
            foreach (Pawn victim in aragorn.Map.mapPawns.AllPawnsSpawned.ToList())
            {
                if (victim == aragorn || !victim.Spawned || victim.Dead || !victim.HostileTo(aragorn)) continue;
                if (victim.Position.DistanceTo(origin) > 3f) continue;
                targeted++;
                DamageWorker.DamageResult result = victim.TakeDamage(new DamageInfo(DamageDefOf.Cut, 60f, 1.5f, -1f, aragorn));
                if (result != null && result.totalDamageDealt > 0f)
                {
                    damaged++;
                    actualDamage += result.totalDamageDealt;
                }
                // Safe positional knockback; an occupied cell is not moved into.
                if (victim.Spawned && !victim.Dead)
                {
                    IntVec3 delta = victim.Position - origin;
                    IntVec3 push = victim.Position + new IntVec3(Math.Sign(delta.x), 0, Math.Sign(delta.z));
                    if (push.InBounds(victim.Map) && push.Walkable(victim.Map) && !push.GetThingList(victim.Map).Any(t => t is Pawn))
                    {
                        IntVec3 beforePush = victim.Position;
                        victim.Position = push;
                        if (victim.Position != beforePush) pushed++;
                    }
                }
            }
            FleckMaker.ThrowDustPuffThick(aragorn.DrawPos, aragorn.Map, 2f, new Color(.30f, .86f, .80f));
            AragornNotificationUI.Feedback(AragornText.F("AR_Ability_SpinResult",
                damaged, targeted, actualDamage.ToString("0.0"), pushed), aragorn);
        }

        // Four persistent mint particles form an arc rotating around Andúril's
        // wielder; rendered during 36 ticks, with a bright moving slash tip.
        private static void DrawSpinSlash(Pawn wielder, int elapsedTicks)
        {
            if (wielder?.Map == null || !wielder.Spawned) return;
            Vector3 center = wielder.DrawPos;
            float baseAngle = (elapsedTicks / 36f) * Mathf.PI * 2f * 1.75f;
            for (int i = 0; i < 5; i++)
            {
                float a = baseAngle - i * .22f;
                float radius = 2.15f - i * .06f;
                Vector3 point = center + new Vector3(Mathf.Cos(a) * radius,
                    .06f, Mathf.Sin(a) * radius);
                FleckMaker.ThrowDustPuffThick(point, wielder.Map, .9f,
                    new Color(.15f, 1f, .83f, .95f));
                if (i == 0)
                    FleckMaker.ThrowLightningGlow(point, wielder.Map, 1.3f);
            }
        }

        private static bool KingLightningTargetValid(Pawn king, LocalTargetInfo target)
        {
            return king != null && king.Spawned && !king.Dead && !king.Downed &&
                king.Map != null && target.IsValid &&
                target.Cell.InBounds(king.Map) &&
                target.Cell.DistanceTo(king.Position) <= 15f;
        }

        public void TargetKingLightning(Pawn king)
        {
            if (!IsSummonedKing(king)) return;
            if (LightningCooldownRemaining > 0)
            {
                Reject(AragornAbilityUI.CooldownReason(LightningCooldownRemaining));
                return;
            }
            var targetParams = new TargetingParameters
            {
                canTargetLocations = true,
                canTargetPawns = true,
                canTargetBuildings = false,
                validator = info => king != null && king.Spawned &&
                    info.Map == king.Map && info.Cell.InBounds(king.Map) &&
                    info.Cell.DistanceTo(king.Position) <= 15f
            };
            Find.Targeter.BeginTargeting(targetParams, target =>
            {
                if (KingLightningTargetValid(king, target))
                    CastKingLightning(king, target.Cell);
                else
                    Reject(AragornText.T("AR_Error_KingLightningRange"));
            }, target =>
            {
                if (king == null || !king.Spawned) return;
                GenDraw.DrawRadiusRing(king.Position, 15f);
                if (KingLightningTargetValid(king, target))
                    GenDraw.DrawRadiusRing(target.Cell, 6f);
            }, target => KingLightningTargetValid(king, target), king);
        }

        private void AutoCastBossKing()
        {
            if (trialBoss == null || trialIndex != 12 || !trialBoss.Spawned || trialBoss.Dead || trialBoss.Downed) return;
            if (LightningCooldownRemaining > 0) return;
            Pawn target = trialBoss.Map.mapPawns.AllPawnsSpawned.FirstOrDefault(p => p.Spawned && !p.Dead && p.HostileTo(trialBoss) && p.Position.DistanceTo(trialBoss.Position) <= 15f);
            if (target != null) CastKingLightning(trialBoss, target.Position);
        }

        private void CastKingLightning(Pawn king, IntVec3 center)
        {
            if (king == null || !king.Spawned || king.Map == null || king.Dead) return;
            if (LightningCooldownRemaining > 0 || center.DistanceTo(king.Position) > 15f) return;
            lastKingLightning = Ticks;
            var possible = king.Map.mapPawns.AllPawnsSpawned
                .Where(p => p.Spawned && !p.Dead && p != king && p.HostileTo(king) && p.Position.DistanceTo(center) <= 6f).ToList();
            // Five visual strikes; only enemy pawns can receive damage.
            // Keep the actual RimWorld DamageResult: armor/genes/modded defenses
            // may reduce or negate the nominal 20 burn damage per strike.
            int damagingHits = 0;
            var damagedVictims = new HashSet<Pawn>();
            float actualDamage = 0f;
            for (int i = 0; i < 5; i++)
            {
                possible.RemoveAll(p => p == null || !p.Spawned || p.Dead);
                Pawn victim = possible.Count > 0 ? possible.RandomElement() : null;
                IntVec3 hitCell = center;
                if (victim != null) hitCell = victim.Position;
                else
                {
                    // Empty cells still receive a visible harmless bolt.
                    for (int attempt = 0; attempt < 20; attempt++)
                    {
                        IntVec3 test = center + new IntVec3(Rand.RangeInclusive(-6, 6), 0, Rand.RangeInclusive(-6, 6));
                        if (test.InBounds(king.Map) && test.DistanceTo(center) <= 6f) { hitCell = test; break; }
                    }
                }
                // ThrowLightningGlow is only a short flash, not a visible bolt.
                // The vanilla weather event draws the actual lightning beam.
                // Keep our targeted burn hit separate from the visual event.
                king.Map.weatherManager.eventHandler.AddEvent(
                    new WeatherEvent_LightningStrike(king.Map, hitCell));
                FleckMaker.ThrowLightningGlow(hitCell.ToVector3Shifted(), king.Map, 1.5f);
                FleckMaker.ThrowDustPuffThick(hitCell.ToVector3Shifted(), king.Map, 1.3f, new Color(.12f, .95f, .86f));
                if (victim != null)
                {
                    // Spectral fire scorches flesh through plate, flak and other
                    // ordinary armor. Keep a genuine Burn damage event so that
                    // RimWorld applies a Burn injury and logs real damage.
                    // This deliberately does not bypass genes, immunity, or
                    // other modded damage resistance.
                    DamageInfo burn = new DamageInfo(DamageDefOf.Burn,
                        AragornMod.Config?.kingLightningDamage ?? 20f, 0f, -1f, king);
                    burn.SetIgnoreArmor(true);
                    DamageWorker.DamageResult result = victim.TakeDamage(burn);
                    if (result != null && result.totalDamageDealt > 0f)
                    {
                        damagingHits++;
                        damagedVictims.Add(victim);
                        actualDamage += result.totalDamageDealt;
                    }
                }
            }
            Log.Message("[Aragorn] King Lightning: " + damagingHits
                + "/5 damaging hits, " + actualDamage.ToString("0.0")
                + " actual damage (center " + center + ").");
            if (king.Faction == Faction.OfPlayer)
                AragornNotificationUI.Feedback(
                    AragornText.F("AR_Ability_LightningResult", damagingHits,
                        damagedVictims.Count, actualDamage.ToString("0.0")),
                    king);
        }

        public static void Reject(string text)
        {
            AragornNotificationUI.Reject(text);
        }

        private static readonly string[] AragornGenes = {
            "WoundHealing_Fast", "Immunity_Strong", "Superclotting", "DarkVision",
            "StrongStomach", "RobustDigestion", "MinTemp_SmallDecrease", "MeleeDamage_Strong", "Pain_Reduced",
            "AptitudeTerrible_Plants", "AptitudeTerrible_Construction", "AptitudeTerrible_Crafting", "AptitudePoor_Artistic"
        };
        private static readonly (string defName, int degree)[] AragornTraits = {
            ("SpeedOffset", 2), ("FastLearner", 0), ("GreatMemory", 0), ("NaturalMood", 1), ("Beauty", 2)
        };

        internal static void PrepareAragorn(Pawn pawn, bool showMessage = true)
        {
            if (pawn == null) return;
            pawn.Name = new NameSingle("Aragorn");
            EnsureAragornAppearance(pawn);
            // Biotech is optional: keep traits/armor/quests without assigning genes.
            if (ModsConfig.BiotechActive && pawn.genes != null)
                foreach (string name in AragornGenes)
                {
                    GeneDef gene = DefDatabase<GeneDef>.GetNamedSilentFail(name);
                    if (gene != null && !pawn.genes.GenesListForReading.Any(g => g.def == gene)) pawn.genes.AddGene(gene, xenogene: true);
                }
            EnsureAragornTraits(pawn);
            if (pawn.apparel != null)
            {
                WearAragorn(pawn, "BotchJob_CrusaderArmor");
                WearAragorn(pawn, "BotchJob_DivineOrderTunic");
            }
            // After rescue, Aragorn must visit the Divine Order smith.
            // Never give the sword here: the reforging quest is now the real unlock.
            if (showMessage && Current.Game?.GetComponent<AragornRescueGame>()?.RescueCompleted != true)
                AragornNotificationUI.Progress("aragorn.initialized", AragornText.T("AR_Notify_AragornReady"), pawn, null);
        }

        private static void EnsureAragornAppearance(Pawn pawn)
        {
            if (pawn?.story == null) return;
            pawn.gender = Gender.Male;
            pawn.story.bodyType = BodyTypeDefOf.Male;
            // A PawnEditor preview must display the same recognizable Aragorn
            // every time, even before he has ever spawned on a map.
            HeadTypeDef aragornHead = DefDatabase<HeadTypeDef>.GetNamedSilentFail("Male_AverageNormal");
            if (aragornHead != null) pawn.story.headType = aragornHead;
            pawn.story.skinColorOverride = new Color(.72f, .57f, .43f);
            pawn.story.HairColor = new Color(.12f, .09f, .07f);
            // Vanilla hair: favor a definite Long-style def, but tolerate
            // heavily modded hair collections where names differ.
            HairDef longHair = DefDatabase<HairDef>.GetNamedSilentFail("Long")
                ?? DefDatabase<HairDef>.AllDefsListForReading.FirstOrDefault(h =>
                    h.defName.IndexOf("Long", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? DefDatabase<HairDef>.AllDefsListForReading.FirstOrDefault(h =>
                    h.defName.IndexOf("Shaggy", StringComparison.OrdinalIgnoreCase) >= 0);
            if (longHair != null) pawn.story.hairDef = longHair;
            else Log.WarningOnce("[Aragorn] No long hair style found among installed HairDefs.", 683124);
            if (pawn.style != null) pawn.style.beardDef = BeardDefOf.NoBeard;
            if (pawn.Drawer?.renderer != null) pawn.Drawer.renderer.SetAllGraphicsDirty();
        }

        private static void EnsureAragornTraits(Pawn pawn)
        {
            if (pawn == null || pawn.story == null || pawn.story.traits == null) return;
            TraitSet set = pawn.story.traits;
            foreach (Trait existing in set.allTraits.ToList())
            {
                bool desired = AragornTraits.Any(t => t.defName == existing.def.defName && t.degree == existing.Degree);
                if (!desired && existing.sourceGene == null) set.RemoveTrait(existing, unsuppressConflicts: true);
            }
            foreach (var entry in AragornTraits)
            {
                TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(entry.defName);
                if (def != null && !set.HasTrait(def, entry.degree))
                    set.GainTrait(new Trait(def, entry.degree), suppressConflicts: true);
            }
            if (pawn.skills != null)
            {
                SkillRecord melee = pawn.skills.GetSkill(SkillDefOf.Melee);
                SkillRecord shooting = pawn.skills.GetSkill(SkillDefOf.Shooting);
                melee.Level = Math.Max(18, melee.Level);
                shooting.Level = Math.Max(18, shooting.Level);
                melee.passion = Passion.Major;
                shooting.passion = Passion.Major;
            }
        }

        private static void WearAragorn(Pawn pawn, string defName)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (def == null) return;
            if (pawn.apparel != null && pawn.apparel.WornApparel.Any(x => x.def == def))
                return; // Preserves quest armor on rescue; no second copy.
            Apparel ap = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null) as Apparel;
            if (ap != null) pawn.apparel.Wear(ap);
        }
    }
}
