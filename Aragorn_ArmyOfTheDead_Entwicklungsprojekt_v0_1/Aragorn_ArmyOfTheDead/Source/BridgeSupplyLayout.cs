using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace AragornArmy
{
    internal static class BridgeSupplyLayout
    {
        internal static void MigrateWork(ref int work, ref float fraction, int oldRequired, int newRequired)
        {
            double progress = Math.Max(0d, Math.Min(1d,
                (work + (double)fraction) / Math.Max(1, oldRequired)));
            double scaled = progress * newRequired;
            work = (int)scaled;
            fraction = (float)(scaled - work);
        }

        internal static int CellsRequired(int wood, int stackLimit) =>
            Math.Max(9, (int)Math.Ceiling(wood / (double)Math.Max(1, stackLimit)));

        // Prefer a contiguous group on the southern shore, close to the sign,
        // never across the bridge approach or in another player's storage zone.
        internal static List<IntVec3> SelectCells(IEnumerable<IntVec3> candidates,
            IntVec3 sign, int needed)
        {
            var ordered = candidates.Distinct().OrderBy(c => c.DistanceTo(sign))
                .ThenBy(c => c.x).ThenBy(c => c.z).ToList();
            var free = new HashSet<IntVec3>(ordered);
            foreach (IntVec3 seed in ordered)
            {
                if (!free.Contains(seed)) continue;
                var visited = new HashSet<IntVec3> { seed };
                var queue = new Queue<IntVec3>();
                var result = new List<IntVec3>();
                queue.Enqueue(seed);
                while (queue.Count > 0 && result.Count < needed)
                {
                    IntVec3 c = queue.Dequeue();
                    result.Add(c);
                    foreach (IntVec3 d in GenAdj.CardinalDirections)
                    {
                        IntVec3 n = c + d;
                        if (free.Contains(n) && visited.Add(n)) queue.Enqueue(n);
                    }
                }
                if (result.Count >= needed) return result;
                // This entire component was too small.
                free.ExceptWith(visited);
            }
            return new List<IntVec3>();
        }

        internal static bool TryCreate(Map map, IntVec3 sign, IntVec3 bank, int wood)
        {
            int stackLimit = Math.Max(1, ThingDefOf.WoodLog.stackLimit);
            int needed = CellsRequired(wood, stackLimit);
            bool Usable(IntVec3 c) => c.InBounds(map) && c.Standable(map) &&
                c.DistanceTo(sign) <= 5f && c.z <= bank.z &&
                Math.Abs(c.x - bank.x) > 1 && c != sign &&
                !c.GetTerrain(map).IsWater && !c.Fogged(map) &&
                c.GetThingList(map).All(t => t.def.CanOverlapZones && !(t is Building)) &&
                map.reachability.CanReach(bank, c, PathEndMode.OnCell,
                    TraverseParms.For(TraverseMode.PassDoors));
            // Respect a suitable manually prepared stockpile in old saves.
            // Never change its name, priority, filter, or cells.
            if (map.zoneManager.AllZones.OfType<Zone_Stockpile>().Any(z =>
                z.GetStoreSettings().AllowedToAccept(ThingDefOf.WoodLog) &&
                z.Cells.Count(c => Usable(c) && c.GetThingList(map).All(t =>
                    t.def.category != ThingCategory.Item || t.def == ThingDefOf.WoodLog)) >=
                    (int)Math.Ceiling(wood / (double)stackLimit)))
                return true;

            var cells = SelectCells(GenRadial.RadialCellsAround(sign, 5f, true)
                .Where(c => Usable(c) && map.zoneManager.ZoneAt(c) == null &&
                    c.GetThingList(map).All(t => t.def.category != ThingCategory.Item ||
                        t.def == ThingDefOf.WoodLog)), sign, needed);
            if (cells.Count == 0)
            {
                Log.WarningOnce("[Aragorn] No sufficient free space for bridge wood stockpile; retrying.", 392742);
                return false;
            }
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
            zone.label = AragornText.T("AR_Bridge_WoodStockpile");
            var settings = zone.GetStoreSettings();
            try
            {
                map.zoneManager.RegisterZone(zone);
                foreach (IntVec3 c in cells) zone.AddCell(c);
                if (zone.CellCount != cells.Count)
                    throw new InvalidOperationException("Bridge stockpile cells were rejected.");
                settings.filter.SetDisallowAll();
                settings.filter.SetAllow(ThingDefOf.WoodLog, true);
                settings.Priority = StoragePriority.Critical;
                Log.Message("[Aragorn] Bridge wood stockpile created: " + cells.Count + " cells.");
                return true;
            }
            catch
            {
                // Remove only the new zone; never alter any prior zone or item.
                if (map.zoneManager.AllZones.Contains(zone)) zone.Delete(false);
                throw;
            }
        }
    }
}
