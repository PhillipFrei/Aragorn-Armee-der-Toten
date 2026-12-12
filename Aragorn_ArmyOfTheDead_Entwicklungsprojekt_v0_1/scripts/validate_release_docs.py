#!/usr/bin/env python3
"""Check published documentation and release identity without claiming a playtest."""
from pathlib import Path
import xml.etree.ElementTree as ET
import hashlib

root = Path(__file__).resolve().parents[1]
mod = root / "Aragorn_ArmyOfTheDead"
version = (mod / "Design/VERSION.txt").read_text(encoding="utf-8").strip()
assert version == "v0.39.9-dev27"
meta = ET.parse(mod / "About/About.xml").getroot()
assert meta.findtext("name") == "ARAGORN – ARMY OF THE DEAD"
assert meta.findtext("packageId") == "aragorn.armyofthedead"
assert [x.text for x in meta.findall("supportedVersions/li")] == ["1.6", "1.7"]
load = ET.parse(mod / "LoadFolders.xml").getroot()
for v in ("1.6", "1.7"):
    assert [x.text for x in load.findall("v" + v + "/li")] == ["/", v]
desc = meta.findtext("description")
assert "native quest log" in desc and "Chronicle of the Oaths" not in desc and len(desc) < 500
assert (mod / "About/PublishedFileId.txt").read_bytes() == b"3841061855"
assert hashlib.sha256((mod / "About/Preview.png").read_bytes()).hexdigest() == "5593d9007b333f79a6317ee07abdb903db486aae729768c8461752938242f88f"
for path in ("Design/MOD_BESCHREIBUNG.md","Design/ABNAHME_DE.md","Design/WORKSHOP_EN.md","Design/DESIGN_LEITFADEN.md","Design/CHANGELOG.md","README_v0.39_DE.txt"):
    assert version in (mod / path).read_text(encoding="utf-8"), path
for path in ("README_DE.md","TESTPLAN_DE.md","scripts/package_mod.py"):
    assert version in (root / path).read_text(encoding="utf-8"), path
for path in (mod / "QuestDesign").glob("*.md"):
    assert "Historische Designreferenz" in path.read_text(encoding="utf-8"), path
guide = (mod / "Design/DESIGN_LEITFADEN.md").read_text(encoding="utf-8")
assert "historisches Architektur- und Entwurfsarchiv" in guide
assert "Die heutigen Klassenprüfungen haben keinen zusätzlichen Ritualschutz" in guide
assert "Paket 5" in guide
acceptance = (mod / "Design/ABNAHME_DE.md").read_text(encoding="utf-8")
assert "Mac M3" in acceptance and "Bogenschützen" in acceptance and "NICHT widerlegt" in acceptance
assert "- [ ]" in acceptance and "- [x]" not in acceptance.lower()
assert version in (mod / "Source/AragornMod.cs").read_text(encoding="utf-8")
for lang in ("German","English"):
    strings = ET.parse(mod / "Languages" / lang / "Keyed/AragornArmy.xml").getroot()
    assert len(strings) == len({x.tag for x in strings})
    assert "Resistenzen" in strings.findtext("AR_Mech_QuestDesc") if lang == "German" else "Resistances" in strings.findtext("AR_Mech_QuestDesc")
print("Current documentation, historical boundary and unchanged Workshop identity OK.")

