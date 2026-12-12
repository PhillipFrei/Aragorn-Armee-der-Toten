"""Compile AP4 production patches with minimal engine doubles.
Tests draw-call arbitration and fallback placement, not visual or Harmony integration."""
from pathlib import Path
import tempfile,subprocess,os
root=Path(__file__).resolve().parents[1]
source=root/'Aragorn_ArmyOfTheDead/Source'
with tempfile.TemporaryDirectory(prefix='aragorn-ap4-') as tmp:
 p=Path(tmp)
 (p/'GhostWeaponRendering.cs').write_text((source/'GhostWeaponRendering.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Program.cs').write_text((root/'scripts/ap4_harness/Program.cs').read_text(encoding='utf-8'),encoding='utf-8')
 (p/'Test.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')
 assert 'class RenderMissingGhostWeapons' not in (source/'CombatOnlyPatches.cs').read_text(encoding='utf-8')
 assert 'class ShowSpectralEquipmentWhileIdle' not in (source/'CombatOnlyPatches.cs').read_text(encoding='utf-8')
 subprocess.run([os.environ.get('DOTNET_EXE','dotnet'),'run','--project',str(p/'Test.csproj'),'-c','Release','--verbosity','quiet'],check=True)
