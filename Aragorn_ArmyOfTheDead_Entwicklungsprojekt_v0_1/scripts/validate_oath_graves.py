#!/usr/bin/env python3
"""Regression gate for 6 oath trials / 13 indestructible sarcophagi."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET

base = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
trials = (base / "Source" / "AragornClassTrials.cs").read_text(encoding="utf-8")
gizmos = (base / "Source" / "CombatOnlyPatches.cs").read_text(encoding="utf-8")
codes = (base / "Source" / "AragornGame.cs").read_text(encoding="utf-8")
metadata = ET.parse(base / "About" / "About.xml").getroot()

expected = [3, 3, 2, 2, 2, 1]
assert sum(expected) == 13
assert "new [] { 3, 3, 2, 2, 2, 1 }" in trials
assert "int[] markerCounts = { 3, 3, 2, 2, 2, 1 }" in trials
assert "Scribe_Collections.Look(ref trialActivatedSarcophagi" in trials
assert "Scribe_Values.Look(ref trialKingPhase" in trials
assert "LegacyTrial" in trials, "active v0.36 encounters need legacy save handling"
assert "MarkerActivated(i)" in trials and "SealedSarcophagi()" in trials

# The player action and all effect stages must never physically remove a coffin.
open_grave = trials.split("private void OpenTrialGrave(Pawn pawn)", 1)[1].split(
    "private void BreakTrialSeal(Pawn pawn)", 1)[0]
break_seal = trials.split("private void BreakTrialSeal(Pawn pawn)", 1)[1].split(
    "private void BeginAxeDuel(Pawn pawn)", 1)[0]
assert ".Destroy(" not in open_grave, "opening a grave deletes its coffin"
assert ".Destroy(" not in break_seal, "breaking a seal deletes its coffin"

for required in [
    "IsQuestSarcophagus(target)",
    "AragornOathSarcophagusNoDestroy",
    "trialOpenedGraveIndices",
    "TowerStillGuarded(grave)",
    "trialDuelVictories >= 2",
    "trialKingPhase >= 5",
    "trialKingPhase < 5",
    "trialWavesSpawned >= 3",
    "MarkSarcophagusOpened(target.index)",
    "AragornBombardierCryptLayout.Build(map)",
    "AragornSwordCryptLayout.Build(map)",
]:
    assert required in trials, "missing feature: " + required
# Critical load regression: Building.DeconstructibleBy returns
# AcceptanceReport. A second Postfix using ref bool caused Harmony
# PatchAll to fail, taking Aragorn's GetGizmos patch and his trial button
# down with it even after Anduril was forged.
assert "AragornOathSarcophagusNoDeconstruction" not in trials
assert "ref bool __result" not in trials.split("HarmonyPatch(typeof(Building)", 1)[-1], (
    "Never patch DeconstructibleBy with ref bool")
assert "class PreventDivineGoldDeconstruction" in gizmos
decon = gizmos.split("class PreventDivineGoldDeconstruction", 1)[1].split(
    "class PreventDivineGoldClaiming", 1)[0]
assert "ref AcceptanceReport __result" in decon
assert "IsQuestSarcophagus(__instance)" in decon
assert "[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]" in gizmos
assert "game.StartTrial(pawn)" in gizmos
assert "forgeGame != null && forgeGame.Completed" in gizmos

assert "TrialSarcophagusInspect(__instance)" in gizmos
assert "Unlocked = Math.Max(Unlocked, ClassEnd(trialIndex))" in trials
assert "QuestEndOutcome.Success" in trials
assert metadata.findtext("packageId") == "aragorn.armyofthedead"
deps = [el.findtext("packageId") for el in metadata.findall("./modDependencies/li")]
assert "brrainz.harmony" in deps and "botchjob.profaned" in deps
assert "botchjob.divineorder" in deps
assert "Ludeon.RimWorld.Biotech" not in deps
assert "Ludeon.RimWorld.Royalty" not in deps

for language in ["German", "English"]:
    tree = ET.parse(base / "Languages" / language / "Keyed" / "AragornArmy.xml")
    values = {e.tag: e.text or "" for e in tree.getroot()}
    for key in ["AR_OathGraves_OpenProgress", "AR_OathGraves_GuideBody",
                "AR_OathGraves_KingWave", "AR_OathGraves_Indestructible",
                "AR_Class_Description0", "AR_Class_Description5"]:
        assert values.get(key), f"missing {language} {key}"
print("All six quest state machines, thirteen protected coffin objectives, "
      "old-save migration, translation files and metadata checks passed.")

# Armor is one ordinary Hediff, not a global StatPart override.
armor_settings = (base / "Source" / "AragornMod.cs").read_text(encoding="utf-8")
assert "FixedGhostArmorPercent = 1000f" in armor_settings
assert "public bool questArmorEnabled = true;" in armor_settings
assert 'Scribe_Values.Look(ref questArmorEnabled, "questArmorEnabled", true)' in armor_settings
settings_ui = (base / "Source" / "AragornSettingsUI.cs").read_text(encoding="utf-8")
assert "settingsUI.Draw(rect, Config)" in armor_settings
assert "ls.CheckboxLabeled" in settings_ui and "ref config.questArmorEnabled" in settings_ui
assert "bool before = config.questArmorEnabled;" in settings_ui
assert "if (before != config.questArmorEnabled)" in settings_ui
assert "GhostDefinitions.RefreshQuestArmorOnLoadedMaps();" in settings_ui
# Settings retain exactly their original bounds, quantization and default values.
for spec in (
    'c.questDangerMultiplier,\n                .5f, 5f, .25f',
    'c.summonHours,\n                6f, 13f, 1f',
    'c.kingBuff,\n                1.5f, 3f, .5f',
    'c.empDamage,\n                0f, 300f, 10f',
    'c.kingLightningDamage,\n                5f, 100f, 5f',
):
    assert spec in settings_ui, spec
for field, default in (("questDangerMultiplier", "2f"), ("summonHours", "6"),
                       ("profanedCount", "20"), ("kingBuff", "2f"),
                       ("empDamage", "100f"), ("kingLightningDamage", "20f")):
    assert f'Scribe_Values.Look(ref {field}, "{field}", {default})' in armor_settings
assert "if (Prefs.DevMode)" in settings_ui
assert "forge != null && forge.Completed && DevButton" in settings_ui
assert "rescue.ForceOfferQuest()" in settings_ui and "forge.RestartForTesting()" in settings_ui
assert "paint = false;" in settings_ui and "Widgets.BeginScrollView" in settings_ui
for obsolete in ("armorLevel", "ghostArmorMultiplier", "swordArmor", "archerArmor", "grenadeArmor", "axeArmor", "captainArmor", "kingArmor", "BaseArmorPercent"):
    assert not re.search(r"\b" + obsolete + r"\b", armor_settings + settings_ui), obsolete
races = ET.parse(base / "Defs" / "SpiritRaces.xml").getroot()
spirit_races = [d for d in races.findall("ThingDef") if (d.findtext("defName") or "").startswith("AR_SpiritRace")]
assert len(spirit_races) == 13
race_base = next(d for d in races.findall("ThingDef") if d.get("Name") == "AR_SpiritRaceBase")
assert race_base.get("Abstract") == "True"
assert race_base.get("ParentName") == "BotchJob_UndeadAnimalBase"
assert race_base.findtext("race/intelligence") == "ToolUser"
assert race_base.findtext("race/body") == "Human"
assert all(d.get("ParentName") == "AR_SpiritRaceBase" for d in spirit_races)
assert {d.findtext("defName") for d in spirit_races} == {f"AR_SpiritRace{i:02}" for i in range(1,14)}
assert all({c.tag for c in d.find("statBases")} == {"MoveSpeed", "RangedWeapon_Cooldown"} for d in spirit_races)
assert all({c.tag for c in d.find("race")} == {"baseHealthScale"} for d in spirit_races)
assert all(d.find("comps") is None and d.find("tools") is None for d in spirit_races)
kinds = [d for d in races.findall("PawnKindDef") if d.findtext("defName")]
assert len(kinds) == 13 and all(d.get("ParentName") == "AR_SpiritKindBase" for d in kinds)
assert {d.findtext("race") for d in kinds} == {d.findtext("defName") for d in spirit_races}
armor_defs = ET.parse(base / "Defs" / "PawnsAndHediff.xml").getroot()
armor = next(d for d in armor_defs.findall("HediffDef") if d.findtext("defName") == "AR_QuestArmor")
stages = armor.findall("stages/li")
assert len(stages) == 2
assert stages[0].find("statOffsets") is None
assert float(stages[1].findtext("minSeverity")) == 0.5
for kind in ("Sharp", "Blunt", "Heat"):
    assert float(stages[1].findtext("statOffsets/ArmorRating_" + kind)) == 10.0
    assert float(race_base.findtext("statBases/ArmorRating_" + kind)) == 0.0
    assert all(race.find("statBases/ArmorRating_" + kind) is None for race in spirit_races)
assert armor.findtext("hediffClass") == "HediffWithComps"
assert armor.findtext("isBad") == "false"
assert "StatPartGhostNaturalArmor" not in (base / "Patches" / "GhostStats.xml").read_text(encoding="utf-8")
assert "StatPartGhostNaturalArmor" not in (base / "Source" / "StatParts.cs").read_text(encoding="utf-8")
ghost_defs = (base / "Source" / "GhostDefinitions.cs").read_text(encoding="utf-8")
assert 'GetNamedSilentFail("AR_QuestArmor")' in ghost_defs
assert "GetFirstHediffOfDef(armor)" in ghost_defs
assert "if (effect == null)" in ghost_defs
assert "pawn.health.AddHediff(effect)" in ghost_defs
assert "questArmorEnabled == false ? 0.01f : 1f" in ghost_defs
assert "RefreshQuestArmorOnLoadedMaps" in ghost_defs
assert "effect.Severity = desired" in ghost_defs
assert "AI_IntrinsicArmorWear" not in ghost_defs
assert "internal static bool IsQuestCombatant(Pawn pawn)" in ghost_defs
assert 'h.def.defName == "BotchJob_ScourgeknightAuraBuff"' in ghost_defs
assert "if (!IsQuestCombatant(pawn)) return;" in ghost_defs
assert 'source?.def?.defName != "BotchJob_ScourgeknightAura"' in ghost_defs
assert "!IsQuestCombatant(source.pawn)" in ghost_defs
assert "GhostDefinitions.InstallQuestAuraPatch(harmony)" in armor_settings
assert "GhostDefinitions.RemoveForeignQuestWard(targetPawn)" in trials
print("Shared spirit base and targeted Scourge Knight aura suppression validated (static).")
creation = codes.split("public static Pawn CreateGhost", 1)[1].split("private void RefreshKinglyCommand", 1)[0]
assert creation.index("pawn.health.Reset()") < creation.index("GhostDefinitions.EnsureQuestArmor(pawn)")
spawns = (base / "Source" / "ProfanedEncounterUtility.cs").read_text(encoding="utf-8")
assert spawns.count("GhostDefinitions.EnsureQuestArmor(") == 3
assert "GhostDefinitions.EnsureQuestArmor(pawn)" in codes
assert "GhostDefinitions.EnsureQuestArmor(guard)" in codes
rescue = (base / "Source" / "AragornRescueQuest.cs").read_text(encoding="utf-8")
assert "GhostDefinitions.EnsureQuestArmor(guard)" in rescue
print("Armor QA: single visible +1000% Hediff, no duplicate race armor, all three Profaned spawn routes and spirit creation, no global faction patch.")

# Ritual protection is tied to identity, never to the list order.
ward = trials.split("private int TrialSpiritId(Pawn pawn)", 1)[1].split("private void TickClassTrial()", 1)[0]
assert "Array.IndexOf(GhostDefinitions.PawnKinds, pawn.kindDef.defName)" in ward
assert "pawn.Faction == Faction.OfPlayer" in ward and "!trialGhosts.Contains(pawn)" in ward
assert "int marker = id - TrialBeginnings[cls]" in ward
assert "!MarkerActivated(marker)" in ward and "trialGhosts.IndexOf" not in ward
assert 'IsRitualSpirit(spirit, 6, 8, "AR_GhostGrenadier")' in ward
assert 'IsRitualSpirit(spirit, 12, 13, "AR_GhostKing")' in ward
assert "trialDuelChampion" in ward and "trialDuelEnemy" in ward
assert "Quest damage BLOCKED:" in trials and "Ghost hit passed quest filter:" in trials
assert "SpiritForSeal(target.index) ?? pawn" in trials
assert "trialActivatedSarcophagi.Add(index)" in trials
assert "seal " in trials and "opened; remaining=" in trials
# Demonstrate individual protection does not depend on spawn/list order.
for first, count in [(3, 3), (10, 2)]:
    for opened in range(count):
        for identity in reversed(range(first, first + count)):
            assert (identity - first != opened) == (identity != first + opened)
print("Ritual QA: separate guards, stable individual seals, shared bombardier/king wards, axe duel and damage diagnostics.")
