using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // Optional decoration only. No global Def changes, no tick or load hooks.
    internal static class AragornQuestLighting
    {
        internal const string LanternName = "BotchJob_ProfanedLantern";

        internal static void InitializeNewLight(Thing thing)
        {
            if (thing == null || !thing.Spawned) return;
            string name = thing.def.defName;
            if (!name.StartsWith("BotchJob_ProfanedBrazier", StringComparison.Ordinal) &&
                !name.StartsWith("BotchJob_ProfanedLantern", StringComparison.Ordinal)) return;
            try
            {
                var fuel = thing.TryGetComp<CompRefuelable>();
                // Refuel uses the native component's capacity/clamp and signals.
                // No physical fuel items, no recurring or load-time replenishment.
                if (fuel != null)
                    fuel.Refuel(Math.Max(0f, fuel.Props.fuelCapacity - fuel.Fuel));
            }
            catch (Exception ex)
            {
                Log.WarningOnce("[Aragorn] Optional light initial fuel: " + ex.Message, 392781);
            }
        }

        private sealed class Plan
        {
            readonly Map map;
            readonly ThingDef def;
            readonly List<IntVec3> protectedCells;
            readonly HashSet<IntVec3> lamps;
            readonly int limit;
            int added;
            internal Plan(Map map, int limit, IEnumerable<IntVec3> reserved)
            {
                this.map = map;
                this.limit = limit;
                def = DefDatabase<ThingDef>.GetNamedSilentFail(LanternName);
                protectedCells = reserved?.Where(c => c.IsValid).ToList() ?? new List<IntVec3>();
                lamps = def == null ? new HashSet<IntVec3>() :
                    new HashSet<IntVec3>(map.listerThings.ThingsOfDef(def).Where(t => t.Spawned).Select(t => t.Position));
            }

            // Lamps are one-cell pass-through furniture in the original mod.
            // If another mod turns them into blocking/multicell objects, omit.
            bool Safe(IntVec3 c)
            {
                if (def == null || def.size.x != 1 || def.size.z != 1 ||
                    def.passability == Traversability.Impassable || !c.InBounds(map) ||
                    !c.Standable(map) || c.GetTerrain(map).IsWater ||
                    c.GetThingList(map).Count != 0 || map.zoneManager.ZoneAt(c) != null ||
                    protectedCells.Any(p => p.DistanceTo(c) <= 2f) ||
                    lamps.Any(p => p.DistanceTo(c) < 3.5f)) return false;
                foreach (IntVec3 p in GenRadial.RadialCellsAround(c, 2f, true))
                {
                    if (!p.InBounds(map)) continue;
                    if (p.GetDoor(map) != null) return false;
                    if (p.GetThingList(map).Any(t => t is Building &&
                        (t.def.defName.IndexOf("Sarcophagus", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         t.def.defName.IndexOf("Coffin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         t.def.defName.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         t.def.defName.IndexOf("Smithy", StringComparison.OrdinalIgnoreCase) >= 0))) return false;
                }
                // Do not occupy a narrow passage, even with pass-through furniture.
                var neighbours = GenAdj.CardinalDirections.Where(d => (c+d).InBounds(map) &&
                    (c+d).Standable(map) && !(c+d).GetTerrain(map).IsWater).ToList();
                return neighbours.Count >= 3 || (neighbours.Count == 2 &&
                    neighbours[0].x * neighbours[1].x + neighbours[0].z * neighbours[1].z == 0);
            }

            void TryPlace(IntVec3 c)
            {
                if (lamps.Count >= limit || !Safe(c)) return;
                try
                {
                    // The cell is empty and checked immediately before spawn.
                    Thing light = ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Steel : null);
                    GenSpawn.Spawn(light, c, map, WipeMode.Vanish);
                    if (!light.Spawned) return;
                    lamps.Add(c);
                    added++;
                    InitializeNewLight(light);
                    if (light.TryGetComp<CompGlower>() == null)
                        Log.WarningOnce("[Aragorn] Profaned lantern has no native glower.", 392782);
                }
                catch (Exception ex)
                {
                    Log.WarningOnce("[Aragorn] Optional lantern placement: " + ex.Message, 392783);
                }
            }

            // Each room has an independent quota, corners first, then side
            // walls at roughly six-cell spacing. Existing lanterns count.
            internal void Room(Func<int,int,IntVec3> point, int x0, int z0, int x1, int z1, int quota)
            {
                int left = x0+1, right=x1-1, low=z0+1, high=z1-1;
                if (right < left || high < low) return;
                IntVec3 a=point(left,low), b=point(right,high);
                int initial = lamps.Count(c => c.x >= Math.Min(a.x,b.x) && c.x <= Math.Max(a.x,b.x) &&
                    c.z >= Math.Min(a.z,b.z) && c.z <= Math.Max(a.z,b.z));
                int before = added;
                var candidates = new List<IntVec3> { point(left,low),point(right,high),
                    point(left,high),point(right,low) };
                for(int x=left+5;x<right-2;x+=6){ candidates.Add(point(x,low)); candidates.Add(point(x,high)); }
                for(int z=low+5;z<high-2;z+=6){ candidates.Add(point(left,z)); candidates.Add(point(right,z)); }
                foreach(var c in candidates)
                {
                    if(initial+added-before>=quota || lamps.Count>=limit) break;
                    TryPlace(c);
                }
            }
            internal void Points(Func<int,int,IntVec3> point, params int[] xy)
            {
                for(int i=0;i+1<xy.Length;i+=2) TryPlace(point(xy[i],xy[i+1]));
            }
            internal void Report(string mission) =>
                Log.Message("[Aragorn] Quest lighting " + mission + ": " + added +
                    " new lanterns; " + lamps.Count + " on map (upper target " + limit + ").");
        }

        static Func<int,int,IntVec3> Relative(IntVec3 origin) =>
            (x,z) => origin+new IntVec3(x,0,z);

        // A decoration failure must not turn a successful map into a failed quest.
        static void Optional(Map map, string mission, int limit, IEnumerable<IntVec3> reserved, Action<Plan> build)
        {
            try { var p = new Plan(map,limit,reserved); build(p); p.Report(mission); }
            catch(Exception ex) { Log.WarningOnce("[Aragorn] Optional quest lighting: "+ex.Message,392784); }
        }

        internal static void Rescue(Map map, IntVec3 prisoner, IntVec3 bank)
        {
            Optional(map,"rescue",40,new[]{prisoner,bank},p=>{
                var c=Relative(map.Center);
                p.Room(c,-6,-4,6,4,4);
                p.Room(c,-13,-10,13,10,8);
                p.Room(c,-26,-20,26,20,24);
                p.Points(c,-9,-14,9,-14,-9,14,9,14,-20,-9,20,-9,-20,10,20,10,
                    -4,-17,4,-17,-8,-30,8,-30);
            });
        }

        internal static void Forge(Map map, IntVec3 smith, IntVec3 hero, IEnumerable<IntVec3> posts)
        {
            Optional(map,"forge",20,posts.Concat(new[]{smith,hero}),p=>{
                var c=Relative(map.Center);
                p.Room(c,-12,-10,-7,10,5);
                p.Room(c,7,-10,12,10,5);
                p.Points(c,-4,-7,4,-7,-4,8,4,8,-10,-3,10,-3,-10,3,10,3,
                    -9,-12,9,-12,-9,12,9,12,-13,-6,13,-6,-13,6,13,6);
            });
        }

        internal static void Trial(Map map, IntVec3 origin, int cls, IEnumerable<IntVec3> coffins)
        {
            int[] targets={32,30,30,26,32,34};
            if(cls<0||cls>=targets.Length) return;
            Optional(map,"trial "+cls,targets[cls],coffins,p=>{
                var c=Relative(origin);
                switch(cls)
                {
                    case 0:
                        Func<int,int,IntVec3> s=(x,y)=>AragornSwordCryptLayout.Cell(map,x,y);
                        Func<int,int,IntVec3> old=(x,y)=>s(x+6,y+6);
                        p.Room(old,2,11,12,24,4);
                        p.Room(old,16,9,29,25,5);
                        p.Room(old,20,3,26,10,2);
                        p.Room(old,36,5,50,27,6);
                        p.Room(s,8,30,24,42,4);
                        p.Room(s,56,14,62,32,4);
                        p.Room(s,8,2,23,11,4);
                        p.Points(old,13,17,31,17,35,18);
                        break;
                    case 1:
                        for(int x=-20;x<=20;x+=20){
                            p.Room(c,x-6,12,x+6,25,4);
                            p.Points(c,x-8,3,x+8,3,x-8,10,x+8,10);
                        }
                        p.Room(c,-32,-11,-23,1,3);
                        p.Room(c,23,-11,32,1,3);
                        p.Points(c,-6,-23,6,-23,-28,6,28,6,-12,-17,12,-17);
                        break;
                    case 2:
                        Func<int,int,IntVec3> b=(x,y)=>new IntVec3(map.Center.x-32+x,0,map.Center.z+23-y);
                        p.Room(b,25,34,39,46,5);
                        p.Room(b,24,20,40,35,5);
                        p.Room(b,3,14,22,35,6);
                        p.Room(b,42,14,61,35,6);
                        p.Room(b,20,2,44,21,8);
                        break;
                    case 3:
                        p.Room(c,-30,-23,-9,-6,6); p.Room(c,9,-23,30,-6,6);
                        p.Room(c,-8,-8,8,3,4); p.Room(c,-6,5,6,17,4);
                        p.Points(c,-12,-25,12,-25,-14,8,14,8,-25,20,25,20,-10,22,10,22);
                        break;
                    case 4:
                        p.Room(c,-22,8,-2,25,7); p.Room(c,2,8,22,25,7);
                        foreach(int z in new[]{-22,-11,0,10})
                            p.Points(c,-30,z,-18,z,-8,z,8,z,18,z,30,z);
                        break;
                    case 5:
                        p.Room(c,-12,7,12,25,10);
                        p.Points(c,-9,13,9,13,-9,19,9,19);
                        p.Room(c,-30,-13,-17,-1,5); p.Room(c,17,-13,30,-1,5);
                        p.Points(c,-6,-23,6,-23,-28,-18,28,-18,-12,-8,12,-8,
                            -28,3,28,3,-24,14,24,14,-19,23,19,23);
                        break;
                }
            });
        }

        internal static void Mech(Map map,IntVec3 center)
        {
            Optional(map,"mech",20,new[]{center},p=>{
                var c=Relative(center);
                p.Room(c,-13,-11,13,11,12);
                p.Points(c,-16,-7,16,-7,-16,7,16,7,-7,-14,7,-14,-7,14,7,14);
            });
        }
    }
}
