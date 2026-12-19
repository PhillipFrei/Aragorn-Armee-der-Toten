#!/usr/bin/env python3
"""Check the quest-only weapon configuration and prevent reintroducing the staff."""
from pathlib import Path
import xml.etree.ElementTree as ET

mod = Path(__file__).resolve().parents[1] / "Aragorn_ArmyOfTheDead"
weapon = ET.parse(mod / "Defs/Anduril.xml").getroot().find("ThingDef")
assert weapon.findtext("defName") == "AR_Anduril"
for field, value in {"tradeability": "None", "generateAllowChance": "0",
                     "generateCommonality": "0", "relicChance": "0"}.items():
    assert weapon.findtext(field) == value, field
for field in ("thingCategories", "tradeTags", "weaponTags"):
    element = weapon.find(field)
    assert element is not None and element.attrib.get("Inherit") == "False" and not list(element), field
assert weapon.find("recipeMaker") is None
assert weapon.find("thingSetMakerTags/li").text == "NonStandardReward"
assert not (mod / "Defs/KingsStaff.xml").exists()
assert not (mod / "Textures/Things/Weapons/AR_KingSpectralStaff.png").exists()
for directory in ("Defs", "Languages", "Source", "Patches"):
    for path in (mod / directory).rglob("*"):
        if path.suffix in (".xml", ".cs") and not any(p in {"obj", "bin"} for p in path.parts):
            assert "AR_KingSpectralStaff" not in path.read_text(encoding="utf-8-sig"), path
guard = (mod / "Source/QuestExclusiveWeapon.cs").read_text(encoding="utf-8")
assert "ThingSetMakerUtility.CanGenerate" in guard and "ThingSetMaker.Generate" in guard
assert 'if (__0?.defName != "AR_Anduril") return true;' in guard
assert 'if (thing?.def?.defName != "AR_Anduril") continue;' in guard
forge = (mod / "Source/AragornForgeQuest.cs").read_text(encoding="utf-8")
assert 'GhostDefinitions.SetFixedWeapon(hero, "AR_Anduril")' in forge
equip = (mod / "Source/GhostDefinitions.cs").read_text(encoding="utf-8")
assert "ThingMaker.MakeThing(def," in equip
print("Quest-only Anduril configuration, native generator guards and full staff removal OK.")
