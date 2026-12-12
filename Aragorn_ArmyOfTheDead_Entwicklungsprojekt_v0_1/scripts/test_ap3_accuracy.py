"""Compile AP3 production patches with minimal engine doubles.
Tests rules and report mutation; real Harmony dispatch is an in-game check."""
from pathlib import Path
import tempfile,subprocess,os
root=Path(__file__).resolve().parents[1]
source=root/'Aragorn_ArmyOfTheDead/Source'
with tempfile.TemporaryDirectory(prefix='aragorn-ap3-') as tmp:
 p=Path(tmp)
 (p/'GhostAccuracy.cs').write_text((source/'GhostAccuracy.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Program.cs').write_text((root/'scripts/ap3_harness/Program.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
