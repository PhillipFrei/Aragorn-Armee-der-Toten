using System;
using RimWorld;
using Verse;

namespace AragornArmy
{
    // Common geometry for the full hall and the smaller recovery workshop.
    // Always use the larger boundary for posts, including old save migration.
    internal static class ForgeExteriorLayout
    {
        internal const int WallX = 12, WallZ = 10;
        internal const int ClearX = 17, ClearZ = 15;
        internal static bool OutsideWall(IntVec3 c, IntVec3 center) =>
            Math.Abs(c.x - center.x) >= WallX + 3 ||
            Math.Abs(c.z - center.z) >= WallZ + 3;

        internal static bool IsNaturalRoof(RoofDef roof) =>
            roof != null && (roof == RoofDefOf.RoofRockThick || roof == RoofDefOf.RoofRockThin || roof.isNatural);

        // Only repair the original prepared footprint. Never remove intact
        // natural rock, player buildings or constructed roofs from old maps.
        // SetRoof and Unfog use the native mesh invalidation pathways.
        internal static int RepairOpenRoofAndFog(Map map)
        {
            IntVec3 center = map.Center;
            int removed = 0;
            for (int dz = -ClearZ; dz <= ClearZ; dz++)
            for (int dx = -ClearX; dx <= ClearX; dx++)
            {
                IntVec3 c = center + new IntVec3(dx, 0, dz);
                if (!c.InBounds(map) || c.GetEdifice(map)?.def?.building?.isNaturalRock == true)
                    continue;
                if (IsNaturalRoof(map.roofGrid.RoofAt(c)))
                {
                    map.roofGrid.SetRoof(c, null);
                    if (IsNaturalRoof(map.roofGrid.RoofAt(c)))
                        throw new InvalidOperationException("Natural forge roof survived at " + c);
                    removed++;
                }
                // The hall is deliberately open. Reveal its cleared floor
                // and walls, and only open walkable cells of its margin.
                if (map.roofGrid.RoofAt(c) == null &&
                    (Math.Abs(dx) <= WallX && Math.Abs(dz) <= WallZ || c.Standable(map)))
                    map.fogGrid.Unfog(c);
            }
            return removed;
        }
    }
}
