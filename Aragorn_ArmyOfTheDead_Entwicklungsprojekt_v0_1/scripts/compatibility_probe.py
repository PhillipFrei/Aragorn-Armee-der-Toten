#!/usr/bin/env python3
"""Read-only source probe: no game files, mod metadata or production ZIP changed."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import xml.etree.ElementTree as ET

p = argparse.ArgumentParser()
p.add_argument("--project", required=True, type=Path)
p.add_argument("--target", choices=("1.6", "1.7"), required=True)
p.add_argument("--rimref", required=True)
p.add_argument("--harmony", required=True)
p.add_argument("--output", required=True, type=Path)
a = p.parse_args()
a.output.mkdir(parents=True, exist_ok=True)
project = a.project.resolve(strict=True)
source = project.parent
original = ET.parse(project).getroot()
name = original.findtext("./PropertyGroup/AssemblyName") or project.stem
for value in (a.rimref, a.harmony):
    if not re.fullmatch(r"[0-9]+(?:\.[0-9]+)+(?:-[A-Za-z0-9.-]+)?", value):
        raise SystemExit("Pin an exact package version, not a floating range")
sources = sorted(x for x in source.rglob("*.cs")
                 if not {"obj", "bin"}.intersection(x.relative_to(source).parts))
if not sources:
    raise SystemExit("No C# sources found")
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
report = {"target": a.target, "git_commit": os.getenv("GITHUB_SHA"),
          "project": str(a.project), "assembly": name, "source_count": len(sources),
          "source_sha256": {str(x.relative_to(source)): sha(x) for x in sources},
          "rimref": a.rimref if a.target == "1.7" else "existing project references",
          "harmony": a.harmony if a.target == "1.7" else "existing project references",
          "result": "not_run", "runtime_status": "not_tested",
          "release_approved": False}
(a.output / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
with tempfile.TemporaryDirectory(prefix="rimworld-compat-") as tmp:
    temp = Path(tmp)
    if a.target == "1.6":
        # Preserve the existing project's exact references and build flags;
        # copy the containing development tree so relative references resolve
        # and no build outputs are written into the original mod.
        dev = source.parent.parent
        copied = temp / "project"
        shutil.copytree(dev, copied, ignore=shutil.ignore_patterns("obj", "bin", "dist", ".git"))
        probe = copied / project.relative_to(dev)
    else:
        # A standalone net10 project using the same actual C# files.
        # Mods with other compile-time dependencies need an explicit adapter.
        probe = temp / "Probe.csproj"
        xml = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
        props = ET.SubElement(xml, "PropertyGroup")
        for key, value in {
            "TargetFramework": "net10.0", "LangVersion": "latest",
            "Nullable": "disable", "AssemblyName": name,
            "EnableDefaultCompileItems": "false", "GenerateAssemblyInfo": "false",
            "CopyLocalLockFileAssemblies": "false", "AllowUnsafeBlocks": "false"
        }.items():
            ET.SubElement(props, key).text = value
        items = ET.SubElement(xml, "ItemGroup")
        for path in sources:
            ET.SubElement(items, "Compile", Include=str(path))
        ET.SubElement(items, "PackageReference", Include="Krafs.Rimworld.Ref", Version=a.rimref, PrivateAssets="all")
        ET.SubElement(items, "PackageReference", Include="Lib.Harmony", Version=a.harmony, PrivateAssets="all")
        ET.ElementTree(xml).write(probe, encoding="utf-8", xml_declaration=True)
    out = temp / "output"
    cmd = ["dotnet", "build", str(probe), "-c", "Release", "--nologo", "-o", str(out)]
    result = subprocess.run(cmd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
    print(result.stdout)
    (a.output / "build.log").write_text(result.stdout, encoding="utf-8")
    report["exit_code"] = result.returncode
    dll = out / (name + ".dll")
    report["result"] = "passed" if result.returncode == 0 and dll.is_file() else "failed"
    if report["result"] == "passed":
        report["compiled_dll_sha256"] = sha(dll)
    (a.output / "report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    raise SystemExit(0 if report["result"] == "passed" else 1)
