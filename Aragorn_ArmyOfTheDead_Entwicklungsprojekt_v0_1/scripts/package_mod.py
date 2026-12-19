#!/usr/bin/env python3
"""Package the playable RimWorld mod with the exact original top-level folder."""
from pathlib import Path
import sys
import subprocess
import hashlib
import zipfile
import xml.etree.ElementTree as ET
from PIL import Image

root = Path(__file__).resolve().parents[1]
mod = root / "Aragorn_ArmyOfTheDead"
subprocess.run([sys.executable, str(root / "scripts" / "generate_world_icons.py")], check=True)
name = "Aragorn_Armee_der_Toten_v0.39.9-dev31_Komplettmod.zip"
out = root / "dist" / name
meta = ET.parse(mod / "About" / "About.xml").getroot()
assert meta.findtext("name") == "ARAGORN – ARMY OF THE DEAD"
assert len(meta.findtext("description")) < 500
assert "Rescue Aragorn" in meta.findtext("description")
assert (mod / "Design" / "VERSION.txt").read_text(encoding="utf-8").strip() == "v0.39.9-dev31"
workshop_id = b"3841061855"
assert (mod / "About" / "PublishedFileId.txt").read_bytes() == workshop_id
preview = (mod / "About" / "Preview.png").read_bytes()
assert preview.startswith(b"\x89PNG\r\n\x1a\n") and len(preview) < 1_000_000
assert hashlib.sha256(preview).hexdigest() == "5593d9007b333f79a6317ee07abdb903db486aae729768c8461752938242f88f"
assert meta.findtext("packageId") == "aragorn.armyofthedead"
assert [x.text for x in meta.findall("supportedVersions/li")] == ["1.6", "1.7"]
load = ET.parse(mod / "LoadFolders.xml").getroot()
for version, framework in [("1.6", b".NETFramework,Version=v4.7.2"), ("1.7", b".NETCoreApp,Version=v10.0")]:
    assert [x.text for x in load.findall("v" + version + "/li")] == ["/", version]
    assembly = mod / version / "Assemblies" / "Aragorn_ArmyOfTheDead.dll"
    assert assembly.is_file() and assembly.stat().st_size >= 4096
    assert assembly.read_bytes().startswith(b"MZ") and framework in assembly.read_bytes()
assert not (mod / "Assemblies").exists()
required = ["About/About.xml", "About/PublishedFileId.txt", "Design/VERSION.txt", "Design/DESIGN_LEITFADEN.md", "Design/CHANGELOG.md", "Design/MOD_BESCHREIBUNG.md", "Design/WORKSHOP_EN.md", "Design/ABNAHME_DE.md", "Defs/AragornRescueQuest.xml",
            "Source/AragornTrialSitePreparation.cs", "Source/AragornQuestLighting.cs",
            "1.6/Assemblies/Aragorn_ArmyOfTheDead.dll", "1.7/Assemblies/Aragorn_ArmyOfTheDead.dll", "LoadFolders.xml"]
required += [f"Textures/Aragorn/Spirits/AR_Ghost_{i:02d}_{direction}.png"
             for i in range(1,14) for direction in ("east","north","south")]
required += [f"Textures/Aragorn/Gizmos/{icon}.png" for icon in
             ("BeginReforging","DevComplete","GhostTrial","GuardForge",
              "KingsLightning","RecallGhosts","SummonGhosts","SwordWhirl","EmpStorm","QuestBook","Notifications")]
required += ["Textures/Aragorn/Buildings/BridgeWorksite.png", "About/ModIcon.png", "About/Preview.png", "Textures/Aragorn/Weapons/Anduril_Reforged.png"]
required += [f"Textures/Aragorn/WorldSites/{icon}.png" for icon in ["RescuePrison","AndurilForge","SwordGraves","ArcherBow","BombardierFlame","AxeOath","CaptainBanner","KingCrown","MechSilence"]]
for rel in required:
    if not (mod / rel).is_file():
        sys.exit("ERROR: missing " + rel)
# Parse every XML and decode every PNG, not just file signatures.
for xml in mod.rglob("*.xml"):
    if not any(part in {"obj", "bin"} for part in xml.parts): ET.parse(xml)
for png in mod.rglob("*.png"):
    with Image.open(png) as picture: picture.verify()
    with Image.open(png) as picture: picture.load()
out.parent.mkdir(parents=True, exist_ok=True)
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=8) as z:
    for file in sorted(mod.rglob("*")):
        if not file.is_file():
            continue
        rel = file.relative_to(mod)
        if any(part in {"obj", "bin", ".git", "__MACOSX", "dist"} for part in rel.parts):
            continue
        if file.name == ".DS_Store":
            continue
        z.write(file, (Path(mod.name) / rel).as_posix())
with zipfile.ZipFile(out) as z:
    assert z.testzip() is None
    assert not any("KingSpectralStaff" in n or "KingsStaff.xml" in n for n in z.namelist())
    names = z.namelist()
    assert all(n.startswith("Aragorn_ArmyOfTheDead/") for n in names)
    assert "Aragorn_ArmyOfTheDead/1.6/Assemblies/Aragorn_ArmyOfTheDead.dll" in names
    assert "Aragorn_ArmyOfTheDead/About/About.xml" in names
    assert z.read("Aragorn_ArmyOfTheDead/Design/VERSION.txt").strip() == b"v0.39.9-dev31"
    assert [n for n in names if n.lower().endswith(".dll")] == ["Aragorn_ArmyOfTheDead/1.6/Assemblies/Aragorn_ArmyOfTheDead.dll", "Aragorn_ArmyOfTheDead/1.7/Assemblies/Aragorn_ArmyOfTheDead.dll"]
    assert not any(n.lower().endswith((".zip", ".log")) for n in names)
    assert z.read("Aragorn_ArmyOfTheDead/About/PublishedFileId.txt") == workshop_id
    assert z.read("Aragorn_ArmyOfTheDead/About/Preview.png") == preview
    assert z.read("Aragorn_ArmyOfTheDead/About/About.xml") == (mod / "About" / "About.xml").read_bytes()
print("PACKAGE OK:", out, "-", len(names), "files;", out.stat().st_size, "bytes")
print("PACKAGE SHA256:", hashlib.sha256(out.read_bytes()).hexdigest())

