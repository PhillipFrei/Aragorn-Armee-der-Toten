using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace AragornArmy
{
    public sealed class ForgeDefenderSlot : IExposable
    {
        public Pawn pending;
        public Pawn pawn;
        public bool deployed;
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
                        IntVec3 cell = GenRadial.RadialCellsAround(forge.Position, 18f, true)
                            .Where(c => c.InBounds(map) && c.Standable(map) && c.GetEdifice(map) == null &&
                                c.GetThingList(map).Count == 0 && c.DistanceTo(forge.Position) >= 5f &&
                                c.DistanceTo(SmithStandCell) > 2f && c.DistanceTo(AragornStandCell) > 2f &&
                                c.GetDoor(map) == null)
                            .OrderBy(c => c.DistanceTo(forge.Position + new IntVec3(i % 2 == 0 ? -7 : 7, 0, -6)))
                            .DefaultIfEmpty(IntVec3.Invalid).First();
                        if (!cell.IsValid) throw new InvalidOperationException("No safe free forge defender cell.");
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
                if (guard.guest != null) guard.guest.Recruitable = false;
                if (guard.GetLord() == null)
                    LordMaker.MakeNewLord(divine,
                        new LordJob_DefendPoint(forge.Position, wanderRadius: 8f, defendRadius: 24f,
                            isCaravanSendable: false, addFleeToil: false), map, new List<Pawn> { guard });
            }
            if (!defendersInitialized && defenderSlots.All(s => s.deployed))
            {
                defendersInitialized = true;
                Log.Message("[Aragorn] Forge garrison initialized: 6 knights, 4 sharpshooters; no replacements.");
            }
        }
    }
}
