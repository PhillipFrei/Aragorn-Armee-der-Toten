#!/usr/bin/env python3
"""Static checks for uniform coffin objectives, save keys, armor and metadata."""
from pathlib import Path
import re
import xml.etree.ElementTree as ET
base = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
trials = (base / "Source/AragornClassTrials.cs").read_text()
codes = (base / "Source/AragornGame.cs").read_text()
assert "int expectedGhosts = 0;" in trials
population = trials.split("private void PopulateClassTrial",1)[1].split("private int TrialSpiritCount",1)[0]
assert "SpawnQuestGhost(" not in population
assert "int[] markerCounts = { 3, 3, 2, 2, 2, 1 }" in trials
assert "arTrialDefeatedSpiritIndices" in trials and "arTrialSimpleRulesApplied" in trials
assert "MigrateSimpleTrial()" in trials
assert "trialDefeatedSpiritIndices.Clear()" in trials
assert "SimpleTrialComplete" in trials
assert "trialKingPhase <" not in trials
assert "if (!TrialReadyToOpen) return;" in trials
assert "arTrialPreparationComplete" in trials
assert "TickTrialPreparation();" in trials
assert "BeginAxeDuel(" not in trials and "BreakTrialSeal(" not in trials
assert "IsQuestSarcophagus(target) ?" in trials
assert "AragornOathSarcophagusNoDestroy" in trials
assert "Unlocked = Math.Max(Unlocked, ClassEnd(trialIndex))" in trials
for lang in ["German", "English"]:
    values = {e.tag: e.text or "" for e in ET.parse(base / "Languages" / lang / "Keyed/AragornArmy.xml").getroot()}
    assert values["AR_SimpleTrial_Awakened"]
    for i in range(6): assert values["AR_Class_Description" + str(i)]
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
