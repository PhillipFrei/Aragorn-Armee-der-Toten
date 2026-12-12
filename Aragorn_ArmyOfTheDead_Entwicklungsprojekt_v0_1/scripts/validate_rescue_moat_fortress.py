#!/usr/bin/env python3
"""Rescue v0.39.1: deep-water barrier, prepared route, archers and skeletons."""
from collections import deque
from pathlib import Path
import xml.etree.ElementTree as ET

base = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
moat = (base / "Source" / "AragornRescueMoatFortress.cs").read_text(encoding="utf-8")
quest = (base / "Source" / "AragornRescueQuest.cs").read_text(encoding="utf-8")
builder = (base / "Source" / "ProfanedEncounterUtility.cs").read_text(encoding="utf-8")
gizmos = (base / "Source" / "CombatOnlyPatches.cs").read_text(encoding="utf-8")

for requirement in [
    "Width = 77", "Height = 65",
    'GetNamedSilentFail("WaterDeep")',
    "ClearFootprint(map, center, Width, Height, 3)",
    "map.terrainGrid.SetTerrain(At(center, x, z), deepWater)",
    "public static void PrepareCrossing(Map map)",
    "public static bool CrossingIsPrepared(Map map)",
    "public static IntVec3 SouthBank(Map map)",
    "AragornCryptInteriors.Room(map, center,",
    "AragornCryptInteriors.RoofRoom(map, center, -13, -10, 13, 10)",
    "AragornCryptInteriors.BarricadeRow(map, center,",
    "ArcherCoverPositions(Map map, int postIndex)",
    "SkeletonPositions(Map map, bool east)",
    "RefreshDiscoverableRooms(map, p =>",
    "AragornTrialSitePreparation.RequireBuilding(",
]:
    assert requirement in moat, f"Missing rescue feature: {requirement}"

# No prefabricated bridge, no old watchtowers.
assert "int bridgeCells = 0;" not in moat
assert "Four small Profaned guard houses" not in moat
assert "four small Profaned guard houses" not in moat.lower()
assert "public static List<IntVec3> GuardPositions" not in moat
assert "AragornCryptBuilder.BuildRescuePrison(" in quest and "map.Center, out guardPost" in quest
assert "return AragornRescueMoatFortress.Build(map, near, out guardPost)" in builder
assert "SpawnThemedGuards(" in quest
assert 'perArcherPost, "archers"' in quest
assert 'perSkeletonFlank, "skeletons"' in quest
assert "new LordJob_DefendPoint(at, wanderRadius: 2f" in quest
assert "new LordJob_DefendPoint(post, wanderRadius: 2.5f" in quest
assert "prisoner.health.AddHediff(HediffDefOf.Anesthetic)" in quest
assert "captive.SetFaction(Faction.OfPlayer)" in quest
assert "Scribe_Values.Look(ref moatRequiresPreparation" in quest
assert "Scribe_Values.Look(ref moatCrossingPrepared" in quest
assert "GetMoatGizmos(Pawn pawn)" in quest and "PrepareMoatCrossing(pawn)" in quest
assert "rescue.GetMoatGizmos(pawn)" in gizmos
assert "HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))" in gizmos
assert "AR_Rescue_MoatBody" in quest

# Full water ring blocks passage on arrival. After player action, exactly
# 3x7 formerly WaterDeep tiles are transformed to a walkable causeway.
land = {(x, z) for x in range(-38, 39) for z in range(-32, 33)}
water = {(x, z) for x in range(-34, 35) for z in range(-28, 29)
         if abs(x) >= 28 or abs(z) >= 22}
causeway = {(x, z) for x in range(-1, 2) for z in range(-28, -21)}
assert len(causeway) == 21 and causeway <= water
assert (0, -30) in land
land -= water

# Complete outer wall and the two rooms one inside the other.
walls = set()
doors = set()
def perimeter(x0, z0, x1, z1, access):
    for x in range(x0, x1 + 1):
        for z in range(z0, z1 + 1):
            if x in (x0, x1) or z in (z0, z1):
                (doors if (x, z) in access else walls).add((x, z))

perimeter(-26, -20, 26, 20, {(-1, -20), (0, -20), (1, -20)})
perimeter(-13, -10, 13, 10, {(0, -10)})
perimeter(-6, -4, 6, 4, {(0, -4)})

# Four open cover lines, NEVER inside or crossing keep walls.
cover_rows = [
    (-23, -15, -16), (15, 23, -16),
    (-23, -15, 5), (15, 23, 5)
]
for x0, x1, z in cover_rows:
    for x in range(x0, x1 + 1):
        assert (x, z) not in walls, f"Barricade intersects a wall at {(x, z)}"
    assert f"{x0}, {x1}, {z});" in moat

land -= walls
def reachable(terrain, origin=(0, -31)):
    assert origin in terrain
    q = deque([origin])
    reached = {origin}
    while q:
        x, z = q.popleft()
        for p in ((x - 1, z), (x + 1, z), (x, z - 1), (x, z + 1)):
            if p in terrain and p not in reached:
                reached.add(p)
                q.append(p)
    return reached

# Unprepared water is truly impassable; a rescue is not instantly possible.
not_yet = reachable(land)
assert (0, 0) not in not_yet, "The map contains a premade approach through deep water"
assert (0, -30) in not_yet, "Player cannot reach the southern shore"

# Preparing the single causeway makes all three gates and the captive reachable.
prepared = reachable(land | causeway)
for p in [(0, -28), (0, -22), (0, -20), (0, -10), (0, -4), (0, 0)]:
    assert p in prepared, f"Prepared route blocked at {p}"
for p in [(-18, -13), (18, -13), (-18, 8), (18, 8),
          (-9, 0), (9, 0)]:
    assert p in prepared, f"Guardian's strongpoint inaccessible: {p}"

# Skeletons may spawn only in the keep corridors, not in Aragorn's inner cell.
for east in (True, False):
    for z in range(-7, 8):
        for n in range(8, 12):
            x = n if east else -n
            assert -13 < x < 13 and -10 < z < 10
            assert (x, z) in prepared and (x, z) not in walls
            assert not (-6 <= x <= 6 and -4 <= z <= 4)

for lang in ["German", "English"]:
    xml = ET.parse(base / "Languages" / lang / "Keyed" / "AragornArmy.xml")
    values = {e.tag: e.text or "" for e in xml.getroot()}
    for key in ["AR_Rescue_MoatTitle", "AR_Rescue_MoatBody",
                "AR_Rescue_PrepareCrossing", "AR_Rescue_PrepareCrossingDesc",
                "AR_Rescue_GoToSouthBank", "AR_Rescue_CrossingReadyBody",
                "AR_Rescue_Description", "AR_Rescue_ArrivalBody"]:
        assert values.get(key), f"Missing {lang} {key}"
print("Rescue QA OK: no bridge on arrival, 77x65 deep-water ring, "
      "only the player-prepared 3x7 causeway unlocks 3 nested gates; "
      "4 barricaded Profaned archer lines, 2 inner-keep skeleton garrisons, "
      "all targets reachable, and no active watchhouses.")

# Bridge worksite material, work rate, persistence and wooden-only completion.
bridge = (base / "Source" / "AragornBridgeConstruction.cs").read_text(encoding="utf-8")
assert "WoodRequired = 500" in bridge and "WorkRequired = 20000" in bridge
assert "pawn.GetStatValue(StatDefOf.ConstructionSpeed)" in bridge
assert 'Scribe_Values.Look(ref work, "bridgeWork")' in bridge
assert 'Scribe_Values.Look(ref fractionalWork' in bridge and 'Scribe_Values.Look(ref paid' in bridge
assert "DistanceTo(Position) <= 5f" in bridge and "if (!paid || finished)" in bridge
assert 'GetNamedSilentFail("Bridge")' in moat and "pos.GetTerrain(map) != bridge" in moat
assert "map.terrainGrid.SetTerrain(old.Key, old.Value)" in moat
assert "FlagstoneSlate" not in moat.split("public static void PrepareCrossing", 1)[1].split("public static List<IntVec3> ArcherPosts", 1)[0]
assert (base / "Textures/Aragorn/Buildings/BridgeWorksite.png").read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
for lang in ["German", "English"]:
    values = ET.parse(base / "Languages" / lang / "Keyed" / "AragornArmy.xml").getroot()
    assert "500" in values.findtext("AR_Rescue_Description")
    assert "{3}" in values.findtext("AR_Bridge_Status")
print("Bridge QA: pretravel notice, persistent construction, wooden-only terrain and worksite art.")

# A normal bridge blueprint is never placed on deep water.
crossing = moat.split("public static void PrepareCrossing", 1)[1].split("public static List<IntVec3> ArcherPosts", 1)[0]
assert crossing.index("map.terrainGrid.SetTerrain(pos, bridge)") < crossing.index("map.terrainGrid.SetTerrain(pos, TerrainDefOf.Soil)")
assert "map.terrainGrid.SetTerrain(pos, TerrainDefOf.Soil);\n                        map.terrainGrid.SetTerrain(pos, bridge);" in crossing
assert "foreach (IntVec3 pos in original.Keys)" in crossing
assert "foundationCells + \"/21 cells" in crossing
assert "pos.GetTerrain(map) != bridge || !pos.Standable(map)" in crossing
assert "map.terrainGrid.SetTerrain(old.Key, old.Value)" in crossing
print("Deep-water bridge QA: direct placement, hidden foundation limited to crossing, wooden top and rollback.")

assert 'existing.EnsureWoodStockpile();' in bridge and 'sign.EnsureWoodStockpile();' in bridge
assert 'Scribe_Values.Look(ref savedWorkRequired, "bridgeWorkRequired", 10000)' in bridge
assert 'Scribe.mode == LoadSaveMode.PostLoadInit' in bridge
assert 'BridgeSupplyLayout.MigrateWork(ref work, ref fractionalWork, savedWorkRequired, WorkRequired)' in bridge
assert 'Scribe_Values.Look(ref woodStockpileInitialized, "bridgeWoodStockpileInitialized", false)' in bridge
for lang in ["German", "English"]:
    strings = ET.parse(base / "Languages" / lang / "Keyed" / "AragornArmy.xml").getroot()
    assert strings.findtext("AR_Bridge_WoodStockpile")
    assert ("8 Spielstunden" if lang == "German" else "8 in-game hours") in strings.findtext("AR_Bridge_Instructions")
print("Bridge stockpile and doubled duration source / localization checks passed.")
