using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace AragornArmy
{
    public sealed class ForgeDefenderSlot : IExposable
    {
        public Pawn pending;
        public Pawn pawn;
        public bool deployed;
        public IntVec3 post = IntVec3.Invalid;
        public bool postLordAssigned;
        public void CommitSpawn()
        {
            if (pending?.Spawned == true)
            {
                pawn = pending;
                pending = null;
                deployed = true;
            }
        }
        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving) CommitSpawn();
            Scribe_Values.Look(ref deployed, "deployed");
            Scribe_Values.Look(ref post, "post", IntVec3.Invalid);
            Scribe_Values.Look(ref postLordAssigned, "postLordAssigned", false);
            Scribe_References.Look(ref pawn, "pawn");
            // A generated pawn whose placement failed must survive Save/Load.
            Scribe_Deep.Look(ref pending, "pending");
        }
    }

    public sealed partial class AragornForgeGame
    {
        private List<ForgeDefenderSlot> defenderSlots = new List<ForgeDefenderSlot>();
        private bool defendersInitialized;
        private int defenderRetryTick;

        private void ExposeDefenders()
        {
            Scribe_Collections.Look(ref defenderSlots, "arForgeDefenderSlots", LookMode.Deep);
            Scribe_Values.Look(ref defendersInitialized, "arForgeDefendersInitialized");
            Scribe_Values.Look(ref defenderRetryTick, "arForgeDefenderRetry");
            if (Scribe.mode == LoadSaveMode.PostLoadInit && defenderSlots == null)
                defenderSlots = new List<ForgeDefenderSlot>();
        }

        // Posts are relative to the HALL center, not the smithy workbench.
        // Knights hold the four approaches; shooters cover all four corners.
        private static readonly IntVec3[] DefenderOffsets = {
            new IntVec3(-15, 0, 0), new IntVec3(15, 0, 0),
            new IntVec3(-5, 0, 13), new IntVec3(5, 0, 13),
            new IntVec3(-5, 0, -13), new IntVec3(5, 0, -13),
            new IntVec3(-15, 0, 12), new IntVec3(15, 0, 12),
            new IntVec3(-15, 0, -12), new IntVec3(15, 0, -12)
        };

        private bool PostUsable(Map map, IntVec3 c, ForgeDefenderSlot slot, bool requireEmpty)
        {
            if (!c.IsValid || !c.InBounds(map) || !c.Standable(map) ||
                c.GetEdifice(map) != null || c.GetDoor(map) != null ||
                !ForgeExteriorLayout.OutsideWall(c, map.Center) ||
                c.DistanceTo(map.Center) > 26f || map.roofGrid.RoofAt(c) != null ||
                c.DistanceTo(SmithStandCell) <= 2f || c.DistanceTo(AragornStandCell) <= 2f)
                return false;
            if (defenderSlots.Any(s => s != slot && s.post.IsValid && s.post.DistanceTo(c) < 2f))
                return false;
            if (requireEmpty && c.GetThingList(map).Count != 0) return false;
            return map.reachability.CanReach(SmithStandCell, c, PathEndMode.OnCell,
                TraverseParms.For(TraverseMode.PassDoors));
        }

        private IntVec3 SelectDefenderPost(Map map, int i, ForgeDefenderSlot slot, bool requireEmpty)
        {
            IntVec3 preferred = map.Center + DefenderOffsets[i];
            return GenRadial.RadialCellsAround(map.Center, 26f, true)
                .Where(c => PostUsable(map, c, slot, requireEmpty))
                .OrderBy(c => c.DistanceTo(preferred))
                .ThenBy(c => c.x).ThenBy(c => c.z)
                .DefaultIfEmpty(IntVec3.Invalid).First();
        }

        private void EnsureForgeDefenders(Map map)
        {
            if (!built || completed || quest == null || quest.State != QuestState.Ongoing ||
                map == null || site == null || map.Parent != site || forge == null ||
                !forge.Spawned || smith == null || smith.Dead || smith.Destroyed) return;
            int now = Find.TickManager.TicksGame;
            if (now < defenderRetryTick) return;
            defenderRetryTick = now + 600;
            Faction divine = site.Faction;
            // Refuse to alter diplomacy if an unrelated faction was assigned by a mod.
            if (divine == null || !divine.Hidden || divine.Name != "Divine Order - Aragorn Forge")
            {
                Log.ErrorOnce("[Aragorn] Forge defenders require the dedicated quest faction.", 392770);
                return;
            }
            Faction enemy = ProfanedEncounterUtility.GetOrCreateFaction();
            if (enemy == null) return;
            divine.SetRelation(new FactionRelation(enemy, FactionRelationKind.Hostile) { baseGoodwill = -100 });
            enemy.SetRelation(new FactionRelation(divine, FactionRelationKind.Hostile) { baseGoodwill = -100 });

            while (defenderSlots.Count < 10) defenderSlots.Add(new ForgeDefenderSlot());
            for (int i = 0; i < 10; i++)
            {
                ForgeDefenderSlot slot = defenderSlots[i];
                if (!slot.deployed && !defendersInitialized)
                {
                    try
                    {
                        string kindName = i < 6 ? "BotchJob_DivineOrderKnight" : "BotchJob_DivineOrderSharpshooter";
                        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
                        if (kind == null) throw new InvalidOperationException("Missing defender PawnKind: " + kindName);
                        IntVec3 cell = PostUsable(map, slot.post, slot, true) ? slot.post :
                            SelectDefenderPost(map, i, slot, true);
                        if (!cell.IsValid) throw new InvalidOperationException("No safe free forge defender cell.");
                        slot.post = cell;
                        if (slot.pending == null) slot.pending = PawnGenerator.GeneratePawn(kind, divine);
                        if (slot.pending == null) throw new InvalidOperationException("Defender generation returned null.");
                        GenSpawn.Spawn(slot.pending, cell, map);
                        slot.CommitSpawn();
                        if (!slot.deployed) throw new InvalidOperationException("Defender did not spawn.");
                    }
                    catch (Exception ex)
                    {
                        slot.CommitSpawn(); // Handles a callback throwing after actual placement.
                        Log.Error("[Aragorn] Forge defender slot " + (i + 1) + " incomplete: " + ex);
                    }
                }
                Pawn guard = slot.pawn;
                if (guard == null || guard.Dead || guard.Destroyed || !guard.Spawned || guard.Map != map) continue;
                if (guard.Faction != divine) continue;
                if (guard.guest != null) guard.guest.Recruitable = false;
                // Migrate old saved garrisons without teleporting, reviving, or
                // generating replacement pawns. Only replace their old singleton lord.
                if (!PostUsable(map, slot.post, slot, false))
                {
                    slot.post = SelectDefenderPost(map, i, slot, false);
                    slot.postLordAssigned = false;
                }
                if (!slot.post.IsValid) continue;
                Lord old = guard.GetLord();
                if (old != null && !slot.postLordAssigned)
                {
                    if (!(old.LordJob is LordJob_DefendPoint) ||
                        old.ownedPawns.Count != 1 || old.ownedPawns[0] != guard) continue;
                    map.lordManager.RemoveLord(old);
                }
                if (guard.GetLord() == null)
                {
                    LordMaker.MakeNewLord(divine,
                        new LordJob_DefendPoint(slot.post, wanderRadius: 1.5f, defendRadius: 24f,
                            isCaravanSendable: false, addFleeToil: false), map, new List<Pawn> { guard });
                    slot.postLordAssigned = guard.GetLord() != null;
                }
            }
            if (!defendersInitialized && defenderSlots.All(s => s.deployed))
            {
                defendersInitialized = true;
                Log.Message("[Aragorn] Forge garrison initialized: 6 knights, 4 sharpshooters; no replacements.");
            }
        }
    }
}
